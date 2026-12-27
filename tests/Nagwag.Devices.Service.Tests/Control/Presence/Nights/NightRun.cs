using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Health.Noticed;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Clocks;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Nights;

/// <summary>
/// A night run through the camera's own presence edges, transition table and event ledger, on one thread, with no board
/// to answer. The sampler's pace, the clear period and the way into Fault and back are done here by hand.
/// </summary>
/// <remarks>
/// The whole controller needs a little real time for each reading, which would make a thousand nights an hour long.
/// </remarks>
internal sealed class NightRun : IDisposable
{
    private static readonly ControllerOptions Options = new();

    private readonly SteppedClock _clock = new();
    private readonly CameraStates _states;
    private readonly NewestEvent _newest = new();
    private readonly EventLedger _ledger;
    private readonly PresenceEdges _edges = new(Options);

    /// <summary>How long the camera has been in the state it is in, which no clock set back touches.</summary>
    private TimeSpan _inState;

    /// <summary>A camera that watches.</summary>
    private NightRun()
    {
        _states = new CameraStates(_clock);
        _ledger = new EventLedger(
            ControllerRig.Area, new ClosedRequests(), _newest, _states, NullLogger<EventLedger>.Instance);
        Feed(StateInput.PartsReady(afterFirstCheck: true));
    }

    /// <summary>What came of each reading of this night, in order.</summary>
    public static IReadOnlyList<NightMoment> MomentsOf(IReadOnlyList<NightReading> night)
    {
        using var run = new NightRun();
        return [.. night.Select(run.Read)];
    }

    /// <summary>Lets the states' lease go.</summary>
    public void Dispose() => _states.Dispose();

    /// <summary>Half a second passes, and then the sensors are read.</summary>
    private NightMoment Read(NightReading reading)
    {
        _clock.Jump(-reading.SetBack);
        FollowHealth(reading.HasFailed);
        _clock.Advance(Options.PresenceSamplePeriod);
        _inState += Options.PresenceSamplePeriod;
        if (_states.Current == OperatingState.Recovery && _inState >= Options.ClearPeriod)
            Feed(StateInput.ClearPeriodEnded());

        var ticket = _states.Ticket;
        var before = NewestId();
        var takenAt = _clock.GetUtcNow();
        var changes = _edges.Observe(ticket, takenAt, reading.Kept);
        var sighting = Sighting.SightingOf(reading.Kept, takenAt, _edges.Visit);
        foreach (var change in changes)
        {
            // As in the controller, a change counts only in the state its reading was taken in.
            if (ticket.Generation == _states.Ticket.Generation)
                Feed(InputOf(change, sighting), sighting);
        }

        return new NightMoment(ticket, HasOpened: NewestId() != before);
    }

    /// <summary>The Eye fails, or every part is back, when that isn't so already.</summary>
    private void FollowHealth(bool hasFailed)
    {
        var isInFault = _states.Current == OperatingState.Fault;
        if (hasFailed && !isInFault)
            Feed(StateInput.RequiredLost(afterFirstCheck: true));
        if (hasFailed || !isInFault)
            return;

        Feed(StateInput.FaultCleared());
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
