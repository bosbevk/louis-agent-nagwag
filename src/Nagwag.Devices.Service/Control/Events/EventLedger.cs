using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Messages.Events;
using Nagwag.Devices.Service.Messages.Events.Holes;
using Nagwag.Devices.Service.State;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Control.Events;

/// <summary>
/// What the camera knows of its events: the one that drives it, the others still open, and the alert's causes. It
/// reads what the event flow brings and follows each change of state, and answers with the inputs the transition
/// table is fed next, so the table stays the only thing that changes the state.
/// </summary>
/// <remarks>
/// Event Sourcing for a pending event's turn: each record keeps its outcomes in order, and when the event is
/// promoted they are fed through the table again, so an event accepted and confirmed while another drove goes on to
/// Tracking instead of waiting for outcomes that already came.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class EventLedger(string area, ClosedRequests closed, ILogger<EventLedger> logger)
{
    /// <summary>The states in which an event drives the camera.</summary>
    private static readonly OperatingState[] DrivingStates = [Detection, Verification, Tracking, Interaction];

    private readonly Dictionary<DeviceEventId, EventRecord> _records = [];
    private long _opened;

    /// <summary>The event that drives the camera now, if one does.</summary>
    public DeviceEventId? Driving { get; private set; }

    /// <summary>Whether the event that drives the camera now was already accepted for a closer look.</summary>
    public bool DrivingAccepted => Driving is { } id && _records[id].Has(OutcomeKind.Accepted);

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
    /// Follows a change of state: a wake opens a new event, a promotion hands the oldest eligible one its turn, and
    /// back in Watching an eligible event is offered. A row that keeps the state changes nothing here.
    /// </summary>
    public IReadOnlyList<StateInput> Follow(StateInput input, Transition transition)
    {
        if (transition.From == transition.To)
            return [];

        // An event drives only inside the driving states, and stops as soon as the camera leaves them.
        if (DrivingStates.Contains(transition.From) && !DrivingStates.Contains(transition.To))
            Driving = null;

        return (transition.To, input.Kind) switch
        {
            (Detection, InputKind.PresenceSensed) => Open(),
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
    private IReadOnlyList<StateInput> Finish(DeviceEventId id) =>
        Causes.Release(id) ? [StateInput.AlertCleared(clearsLastCause: Causes.Count == 0)] : [];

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
        return Causes.Release(id) ? [StateInput.AlertCleared(clearsLastCause: Causes.Count == 0)] : [];
    }

    /// <summary>A wake opens a new event in the camera's area, and it drives the camera.</summary>
    private IReadOnlyList<StateInput> Open()
    {
        var record = new EventRecord(DeviceEventId.New(), area, _opened++);
        _records.Add(record.Id, record);
        Driving = record.Id;
        return [];
    }

    /// <summary>The oldest eligible event takes its turn, and its outcomes are fed again in their order.</summary>
    private IReadOnlyList<StateInput> Promote()
    {
        var record = OldestEligible();
        if (record is null)
            return [];

        Driving = record.Id;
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
