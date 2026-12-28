using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health.Reporting.Noticed;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Noticed;
using Nagwag.Devices.Service.Messages.Events;
using Nagwag.Devices.Service.Messages.Events.Holes;
using Nagwag.Devices.Service.State;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Control.Events;

/// <summary>
/// What the camera knows of its events: the one that drives it, the others still open, and the alert's causes. It
/// reads what the event flow brings and follows each row the transition table takes, and answers with the inputs the
/// table is fed next, so the table stays the only thing that changes the state.
/// </summary>
/// <remarks>
/// Event Sourcing for a pending event's turn: each record keeps its outcomes in order, and when the event is
/// promoted they are fed through the table again, so an event accepted and confirmed while another drove goes on to
/// Tracking instead of waiting for outcomes that already came.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class EventLedger(
    string area, ClosedRequests closed, NewestEvent newestEvent, CallersPace pace, CameraStates states,
    ILogger<EventLedger> logger)
{
    private readonly Dictionary<DeviceEventId, EventRecord> _records = [];
    private long _opened;
    private long _lastVisit;

    /// <summary>The event that drives the camera now, if one does.</summary>
    public DeviceEventId? Driving { get; private set; }

    /// <summary>Whether the event that drives the camera now was already accepted for a closer look.</summary>
    public bool DrivingAccepted => Driving is { } id && _records[id].Has(OutcomeKind.Accepted);

    /// <summary>Whether the visit this sighting belongs to has no event yet.</summary>
    public bool IsNewVisit(Sighting sighting) => sighting.Visit != _lastVisit;

    /// <summary>The open reasons to be in Alert.</summary>
    public AlertCauses Causes { get; } = new();

    /// <summary>The record of this event, if the camera made it.</summary>
    public EventRecord? Find(DeviceEventId id) => _records.GetValueOrDefault(id);

    /// <summary>
    /// Reads one input from the event flow, in the state the camera is in, and answers what the table gets.
    /// </summary>
    public IReadOnlyList<StateInput> Read(FlowInput input, OperatingState current) => input switch
    {
        FlowInput.EventOutcome outcome => ReadOutcome(outcome, current),
        FlowInput.AlertControl { Kind: AlertControlKind.Request } control => Request(control.RequestId),
        FlowInput.AlertControl control => Clear(control.RequestId),
        _ => []
    };

    /// <summary>
    /// Follows each row the table takes: a wake opens a new event from the sighting that made it, a promotion hands the
    /// oldest eligible one its turn, and back in Watching an eligible event is offered. Of the rows that keep the
    /// state, only somebody sensed opens an event, and none gives an input back.
    /// </summary>
    public IReadOnlyList<StateInput> Follow(StateInput input, Transition transition, Sighting? sighting)
    {
        if (transition.From == transition.To && input.Kind != InputKind.PresenceSensed)
            return [];

        // An event drives only inside the driving states, and stops as soon as the camera leaves them.
        if (DrivingStates.Includes(transition.From) && !DrivingStates.Includes(transition.To))
            Drive(null);

        return (transition.To, input.Kind) switch
        {
            (_, InputKind.PresenceSensed) => Open(sighting, transition),
            (Detection, InputKind.PendingWaiting) => Promote(),
            (Watching, _) => InWatching(),
            _ => []
        };
    }

    /// <summary>An outcome, checked against the event's record before it is written and passed on.</summary>
    private IReadOnlyList<StateInput> ReadOutcome(FlowInput.EventOutcome outcome, OperatingState current)
    {
        var id = outcome.EventId;
        if (!_records.TryGetValue(id, out var record))
        {
            var unknown = new UnknownEventHoles(id.ToString());
            return Refused(EventLedgerMessage.UnknownEvent, unknown);
        }

        if (record.Area != outcome.Area)
        {
            var elsewhere = new OtherAreaHoles(id.ToString(), outcome.Area, record.Area);
            return Refused(EventLedgerMessage.OtherArea, elsewhere);
        }

        if (record.IsFinished || record.Has(outcome.Kind))
            return [];

        if (outcome.Kind == OutcomeKind.Confirmed && !record.Has(OutcomeKind.Accepted))
        {
            var invalid = new ConfirmedBeforeAcceptedHoles(id.ToString());
            return Refused(EventLedgerMessage.ConfirmedBeforeAccepted, invalid);
        }

        var isDriving = Driving == id;
        record.Write(outcome.Kind, isDriving);

        // The board takes back what it had accepted, so whoever is in view is to be noticed anew.
        if (outcome.Kind == OutcomeKind.NotConfirmed && record.Has(OutcomeKind.Accepted))
            states.LookAfresh();
        // From the first person it confirms, of an event that waits too, leaving the door ends a visit.
        if (outcome.Kind == OutcomeKind.Confirmed)
            states.NoteConfirmed();

        return outcome.Kind switch
        {
            OutcomeKind.DangerConfirmed => Danger(id),
            OutcomeKind.Finished => Finish(id),
            _ => Moved(outcome.Kind, isDriving, current)
        };
    }

    /// <summary>An outcome that moves a driving event; one for a pending event may earn it its turn at once.</summary>
    private IReadOnlyList<StateInput> Moved(OutcomeKind kind, bool isDriving, OperatingState current)
    {
        var moved = kind switch
        {
            OutcomeKind.Accepted => StateInput.Accepted(isDriving),
            OutcomeKind.Confirmed => StateInput.Confirmed(isDriving),
            _ => StateInput.NotConfirmed(isDriving)
        };

        return current == Watching ? [moved, .. InWatching()] : [moved];
    }

    /// <summary>A danger is a cause in every state, and goes straight to Alert from any state that can.</summary>
    private IReadOnlyList<StateInput> Danger(DeviceEventId id)
    {
        Causes.AddDanger(id);
        return [StateInput.DangerConfirmed(forOpenEvent: true)];
    }

    /// <summary>A finished event releases its own danger, and only it.</summary>
    private IReadOnlyList<StateInput> Finish(DeviceEventId id) => Causes.Release(id) ? Released() : [];

    /// <summary>A cause of the alert has ended, so the camera looks afresh, whichever event drives it.</summary>
    private IReadOnlyList<StateInput> Released()
    {
        states.LookAfresh();
        return [StateInput.AlertCleared(clearsLastCause: Causes.Count == 0)];
    }

    /// <summary>
    /// An authorised request is a new cause, in every state, only if it is neither open nor closed already.
    /// </summary>
    private IReadOnlyList<StateInput> Request(AlertRequestId id)
    {
        if (closed.IsClosed(id) || Causes.Holds(id))
            return [StateInput.AlertRequested(isNewRequest: false)];

        Causes.Open(id);
        return [StateInput.AlertRequested(isNewRequest: true)];
    }

    /// <summary>A clear closes its request first, then ends that request's cause if it is open.</summary>
    private IReadOnlyList<StateInput> Clear(AlertRequestId id)
    {
        if (!closed.IsClosed(id) && !Causes.Holds(id))
        {
            var unknown = new UnknownRequestHoles(id.ToString());
            logger.LogWarning("{Warning}", MessageText.Format(EventLedgerMessage.UnknownRequest, unknown));
        }

        // The marker is written before the cause goes, so no moment leaves the request neither open nor closed.
        closed.Close(id);
        return Causes.Release(id) ? Released() : [];
    }

    /// <summary>
    /// Somebody noticed opens a new event in the camera's area, which drives the camera it woke and waits where the
    /// state stays. It is one line on the log, written here and nowhere else.
    /// </summary>
    private IReadOnlyList<StateInput> Open(Sighting? sighting, Transition transition)
    {
        // Only a sensor's reading notices somebody, so an event with no sighting is a fault in our own code.
        ArgumentNullException.ThrowIfNull(sighting);

        var record = new EventRecord(DeviceEventId.New(), area, _opened++);
        _records.Add(record.Id, record);

        var noticed = new NoticedEvent(record.Id, sighting.NoticedAtUtc, sighting.NoticedBy, IsDriving: false);

        // Before the health page shows the event, so nobody who read of it there is held back for a minute.
        pace.Quicken();
        newestEvent.Open(noticed);
        _lastVisit = sighting.Visit;
        if (transition.From != transition.To)
            Drive(record.Id);

        var opened = new EventOpenedHoles(
            record.Id.ToString(), transition.From, HealthLines.Named(sighting.NoticedBy));
        logger.LogInformation("{Opened}", MessageText.Format(EventLedgerMessage.EventOpened, opened));
        return [];
    }

    /// <summary>Which event drives the camera from now on, or none, told to the health page as it is set.</summary>
    private void Drive(DeviceEventId? driving)
    {
        Driving = driving;
        newestEvent.Drive(driving);
    }

    /// <summary>The oldest eligible event takes its turn, and its outcomes are fed again in their order.</summary>
    private IReadOnlyList<StateInput> Promote()
    {
        var record = OldestEligible();
        if (record is null)
            return [];

        Drive(record.Id);
        return record.TakeTurn();
    }

    /// <summary>
    /// What a camera in Watching is fed first: a cause still open takes it back to Alert, and only with none open is a
    /// pending event that earned its turn offered.
    /// </summary>
    private IReadOnlyList<StateInput> InWatching()
    {
        if (Causes.Count > 0)
            return [StateInput.AlertStanding(hasOpenCause: true)];

        return OldestEligible() is null ? [] : [StateInput.PendingWaiting(isEligible: true)];
    }

    /// <summary>The eligible event whose record was opened first, if any.</summary>
    private EventRecord? OldestEligible() =>
        _records.Values.Where(record => record.IsEligible).MinBy(record => record.Order);

    /// <summary>Logs why an outcome changed nothing, and answers no input.</summary>
    private IReadOnlyList<StateInput> Refused<THoles>(EventLedgerMessage message, THoles holes)
        where THoles : notnull
    {
        logger.LogWarning("{Warning}", MessageText.Format(message, holes));
        return [];
    }
}
