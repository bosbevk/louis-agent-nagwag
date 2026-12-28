using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Health.Noticed;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Clocks;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Nights;

/// <summary>
/// A night run through the camera's own presence edges, transition table and event ledger, on one thread, with a board
/// that answers or none. The sampler's pace, the clear period and the way into Fault and back are done here by hand.
/// </summary>
/// <remarks>
/// The whole controller needs a little real time for each reading, which would make a thousand nights an hour long.
/// </remarks>
internal sealed class NightRun : IDisposable
{
    private readonly ControllerOptions _options;
    private readonly SteppedClock _clock = new();
    private readonly CameraStates _states;
    private readonly NewestEvent _newest = new();
    private readonly EventLedger _ledger;
    private readonly PresenceEdges _edges;
    private readonly PriorityQueue<FlowInput, (int DueAt, int Order)> _words = new();
    private readonly int? _board;
    private readonly bool _notesWhileBusy;

    /// <summary>How long the camera has been in the state it is in, which no clock set back touches.</summary>
    private TimeSpan _inState;

    /// <summary>How many readings there were before this one.</summary>
    private int _at;

    /// <summary>How many words the board has said or will say.</summary>
    private int _said;

    /// <summary>
    /// A camera that watches by these numbers, with the board this number makes or none, told of somebody sensed in
    /// every state or only in Watching and Recovery.
    /// </summary>
    private NightRun(ControllerOptions options, int? board = null, bool notesWhileBusy = true)
    {
        _options = options;
        _edges = new PresenceEdges(options);
        _board = board;
        _notesWhileBusy = notesWhileBusy;
        _states = new CameraStates(_clock);
        _ledger = new EventLedger(
            ControllerRig.Area, new ClosedRequests(), _newest, OpenPace.Create(), _states,
            NullLogger<EventLedger>.Instance);
        Feed(StateInput.PartsReady(afterFirstCheck: true));
    }

    /// <summary>What came of each reading of this night, in order, with no board to answer.</summary>
    public static IReadOnlyList<NightMoment> MomentsOf(IReadOnlyList<NightReading> night) =>
        MomentsOf(night, new ControllerOptions());

    /// <summary>The same for a camera that runs by these numbers.</summary>
    public static IReadOnlyList<NightMoment> MomentsOf(IReadOnlyList<NightReading> night, ControllerOptions options)
    {
        using var run = new NightRun(options);
        return [.. night.Select(run.Read)];
    }

    /// <summary>
    /// What came of each reading of the night with this number, in order, with a board that answers every event. The
    /// camera notes somebody sensed in every state, or only in Watching and Recovery.
    /// </summary>
    public static IReadOnlyList<NightMoment> MomentsWithABoardOf(
        IReadOnlyList<NightReading> night, int number, bool notesWhileBusy)
    {
        using var run = new NightRun(new ControllerOptions(), number, notesWhileBusy);
        return [.. night.Select(run.Read)];
    }

    /// <summary>Lets the states' lease go.</summary>
    public void Dispose() => _states.Dispose();

    /// <summary>Half a second passes, and then the sensors are read.</summary>
    private NightMoment Read(NightReading reading)
    {
        _clock.Jump(-reading.SetBack);
        FollowHealth(reading);
        HearTheBoard();
        _clock.Advance(_options.PresenceSamplePeriod);
        _inState += _options.PresenceSamplePeriod;
        if (_states.Current == OperatingState.Recovery && _inState >= _options.ClearPeriod)
            Feed(StateInput.ClearPeriodEnded());

        var ticket = _states.Ticket;
        var before = NewestId();
        var takenAt = _clock.GetUtcNow();
        var changes = _edges.Observe(ticket, takenAt, reading.Kept);
        var sighting = Sighting.SightingOf(reading.Kept, takenAt, _edges.Visit);
        foreach (var change in changes)
        {
            // As in the controller, a change counts only in the state its reading was taken in.
            if (ticket.Generation == _states.Ticket.Generation && IsHeard(change))
                Feed(InputOf(change, sighting), sighting);
        }

        var newest = NewestId();
        var opened = newest == before ? null : newest;
        if (opened is { } id)
            LetTheBoardAnswer(id);
        _at++;
        return new NightMoment(ticket, HasOpened: opened is not null);
    }

    /// <summary>Whether the camera is told of this change in the state it is in.</summary>
    private bool IsHeard(PresenceChange change) =>
        _notesWhileBusy || change != PresenceChange.Sensed ||
        _states.Current is OperatingState.Watching or OperatingState.Recovery;

    /// <summary>
    /// What the board will say of an event that opened now, each word some seconds after the one before: that it isn't
    /// confirmed, that it is and then ends, or that it is a danger that ends.
    /// </summary>
    private void LetTheBoardAnswer(DeviceEventId id)
    {
        if (_board is not { } board)
            return;

        // Made from the night and the reading alone, so an event has the same answer whatever opened before it.
        var random = new Random(board * 100_003 + _at);
        OutcomeKind[] answer = random.Next(3) switch
        {
            0 => [OutcomeKind.Accepted, OutcomeKind.NotConfirmed],
            1 => [OutcomeKind.Accepted, OutcomeKind.Confirmed, OutcomeKind.Finished],
            _ => [OutcomeKind.DangerConfirmed, OutcomeKind.Finished]
        };
        var dueAt = _at + 1 + random.Next(20);
        foreach (var kind in answer)
        {
            // Two words due at one reading are heard in the order they were given.
            _words.Enqueue(new FlowInput.EventOutcome(id, ControllerRig.Area, kind), (dueAt, _said++));
            dueAt += 2 + random.Next(120);
        }
    }

    /// <summary>The camera takes every word of the board that is due.</summary>
    private void HearTheBoard()
    {
        while (_words.TryPeek(out var word, out var turn) && turn.DueAt <= _at)
        {
            _words.Dequeue();
            foreach (var next in _ledger.Read(word, _states.Current))
                Feed(next);
        }
    }

    /// <summary>
    /// The Eye fails, or every part is back, when that isn't so already. On its way back it stays in Boot for as long
    /// as its parts are being checked.
    /// </summary>
    private void FollowHealth(NightReading reading)
    {
        if (reading.HasFailed && _states.Current != OperatingState.Fault)
            Feed(StateInput.RequiredLost(afterFirstCheck: true));
        if (reading.HasFailed)
            return;

        if (_states.Current == OperatingState.Fault)
            Feed(StateInput.FaultCleared());
        if (_states.Current == OperatingState.Boot && !reading.IsBeingChecked)
            Feed(StateInput.PartsReady(afterFirstCheck: true));
    }

    /// <summary>Feeds an input to the table, and whatever the ledger answers after it.</summary>
    private void Feed(StateInput input, Sighting? sighting = null)
    {
        if (!_states.TryChange(input, out var transition))
            return;

        if (transition.From != transition.To)
            _inState = TimeSpan.Zero;
        foreach (var next in _ledger.Follow(input, transition, sighting))
            Feed(next);
    }

    /// <summary>What the table hears of a change, as the controller tells it.</summary>
    private StateInput InputOf(PresenceChange change, Sighting sighting) => change switch
    {
        PresenceChange.Sensed => StateInput.PresenceSensed(_ledger.IsNewVisit(sighting)),
        PresenceChange.Gone => StateInput.PresenceGone(_ledger.DrivingAccepted),
        PresenceChange.InZone => StateInput.TargetInZone(),
        _ => StateInput.TargetLeft()
    };

    /// <summary>The newest event's id, or none before the first.</summary>
    private DeviceEventId? NewestId() => _newest.In(_states.Current)?.EventId;
}
