using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control.Events;

/// <summary>
/// One event the camera made: its id, its area, when the ledger opened it, and every outcome the flow brought for it,
/// in order. It says whether the event is over and whether it has earned a turn to drive the camera.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0009-an-event-is-written-down-before-it-is-answered.md">decision record 0009: an event is written down before it is answered</seealso>
public sealed class EventRecord(DeviceEventId id, string area, long order)
{
    private readonly List<OutcomeKind> _outcomes = [];

    /// <summary>The event's id.</summary>
    public DeviceEventId Id { get; } = id;

    /// <summary>The area the event was made in.</summary>
    public string Area { get; } = area;

    /// <summary>Its place in the order the ledger opened its records, so the oldest goes first.</summary>
    public long Order { get; } = order;

    /// <summary>The outcomes written for it, in the order they came.</summary>
    public IReadOnlyList<OutcomeKind> Outcomes => _outcomes;

    /// <summary>Whether the board gave the event its final word.</summary>
    public bool IsFinished { get; private set; }

    /// <summary>Whether it has earned a turn to drive the camera and hasn't had it yet.</summary>
    public bool IsEligible { get; private set; }

    /// <summary>Whether this outcome is already written.</summary>
    public bool Has(OutcomeKind kind) => _outcomes.Contains(kind);

    /// <summary>
    /// Writes an outcome. An Accepted, or a Confirmed after one, earns a turn while the event isn't driving; Finished
    /// ends the event and any turn it had earned.
    /// </summary>
    public void Write(OutcomeKind kind, bool isDriving)
    {
        _outcomes.Add(kind);

        if (kind == OutcomeKind.Finished)
        {
            IsFinished = true;
            IsEligible = false;
            return;
        }

        if (!isDriving && kind is OutcomeKind.Accepted or OutcomeKind.Confirmed)
            IsEligible = true;
    }

    /// <summary>
    /// Takes the turn the event earned, and gives back its outcomes that move a driving event, to be fed again in
    /// their order.
    /// </summary>
    public IReadOnlyList<StateInput> TakeTurn()
    {
        IsEligible = false;
        return [.. _outcomes.Select(Replay).OfType<StateInput>()];
    }

    /// <summary>An outcome as the driving event's input again, or none for one that doesn't move the camera.</summary>
    private static StateInput? Replay(OutcomeKind kind) => kind switch
    {
        OutcomeKind.Accepted => StateInput.Accepted(forDrivingEvent: true),
        OutcomeKind.Confirmed => StateInput.Confirmed(forDrivingEvent: true),
        OutcomeKind.NotConfirmed => StateInput.NotConfirmed(forDrivingEvent: true),
        _ => null
    };
}
