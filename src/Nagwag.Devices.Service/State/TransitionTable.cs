using System.Diagnostics.CodeAnalysis;
using Nagwag.Devices.Contract.State;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.State;

/// <summary>
/// Every change of the camera's state, one row each: the states it leaves, the input, the guard on that input and the
/// state it enters. An input with no row for the current state finds nothing, and the state stays where it is.
/// </summary>
/// <remarks>
/// A table-driven state machine: the rows are data, read in one place, so what makes the camera change state can be
/// checked row by row against Rev L's words, and nothing outside the table picks a destination.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public static class TransitionTable
{
    /// <summary>The states a danger or an alert request takes to Alert.</summary>
    private static readonly OperatingState[] Alertable =
        [Watching, Detection, Verification, Tracking, Interaction, Recovery];

    /// <summary>
    /// The states a lost required part takes to Fault. Boot has its own row, which waits for its check.
    /// </summary>
    private static readonly OperatingState[] Running =
        [Watching, Detection, Verification, Tracking, Interaction, Alert, Recovery];

    /// <summary>The states whose ongoing work is retried after it fails.</summary>
    private static readonly OperatingState[] Retrying = [Watching, Recovery];

    /// <summary>
    /// The states that keep the alert's causes without acting on them, while the hardware isn't ready.
    /// </summary>
    private static readonly OperatingState[] Unready = [Boot, Fault];

    /// <summary>The states that are already busy with a visit.</summary>
    private static readonly OperatingState[] Busy = [Detection, Verification, Tracking, Interaction, Alert];

    /// <summary>
    /// The rows, numbered as the plan numbers them, each with Rev L's words above it, or ours where Rev L has none.
    /// </summary>
    private static readonly Row[] Rows =
    [
        // "Required services report ready → Watching"
        new(1, [Boot], InputKind.PartsReady, input => input.AfterFirstCheck, Watching),
        // "A failed mandatory check → Fault"; a part not yet answered is no failure
        new(2, [Boot], InputKind.RequiredLost, input => input.AfterFirstCheck, Fault),
        // "Any configured wake event → Detection"
        new(3, [Watching], InputKind.PresenceSensed, Always, Detection),
        // a pending event, promoted when it may drive
        new(4, [Watching], InputKind.PendingWaiting, input => input.IsEligible, Detection),
        // "Detection event accepted for inspection"
        new(5, [Detection], InputKind.Accepted, input => input.ForDrivingEvent, Verification),
        // "Event disappears with no corroboration → Recovery"
        new(6, [Detection], InputKind.PresenceGone, input => !input.DrivingEventAccepted, Recovery),
        // "Candidate confirmed → Tracking"
        new(7, [Verification], InputKind.Confirmed, input => input.ForDrivingEvent, Tracking),
        // "Insufficient evidence → Recovery"
        new(8, [Verification], InputKind.NotConfirmed, input => input.ForDrivingEvent, Recovery),
        // "Target enters interaction range → Interaction"
        new(9, [Tracking], InputKind.TargetInZone, Always, Interaction),
        // "Track lost → Recovery"
        new(10, [Tracking], InputKind.PresenceGone, Always, Recovery),
        // "Visitor leaves → Recovery"
        new(11, [Interaction], InputKind.TargetLeft, Always, Recovery),
        // "Threat rule met → Alert", "configured danger → Alert"
        new(12, Alertable, InputKind.DangerConfirmed, input => input.ForOpenEvent, Alert),
        // "an authorised user requests alert mode"
        new(13, Alertable, InputKind.AlertRequested, input => input.IsNewRequest, Alert),
        // in Alert, a new cause joins the others and the state stays
        new(14, [Alert], InputKind.DangerConfirmed, input => input.ForOpenEvent, Alert),
        new(14, [Alert], InputKind.AlertRequested, input => input.IsNewRequest, Alert),
        // "Owner or policy clears the alert, or authorised stop is received … → Recovery"
        new(15, [Alert], InputKind.AlertCleared, input => input.ClearsLastCause, Recovery),
        // "Clear period completes → Watching"
        new(16, [Recovery], InputKind.ClearPeriodEnded, Always, Watching),
        // "New sensor event → Detection"
        new(17, [Recovery], InputKind.PresenceSensed, Always, Detection),
        // "Health failure → Fault", "Device fault → Fault"
        new(18, Running, InputKind.RequiredLost, Always, Fault),
        // "Fault is cleared and self-tests pass → Boot"
        new(19, [Fault], InputKind.FaultCleared, Always, Boot),
        // in Alert, one cause cleared while another is left, and the state stays
        new(20, [Alert], InputKind.AlertCleared, input => !input.ClearsLastCause, Alert),
        // the state's failed work waits its pause, and the state stays
        new(21, Retrying, InputKind.WorkFailed, input => input.IsCurrentGeneration, null),
        // the state's failed work starts again, and the state stays
        new(22, Retrying, InputKind.RetryWork, input => input.IsCurrentGeneration, null),
        // back in Watching with a cause still open: "A defined rule is met, or an authorised user requests alert mode"
        new(23, [Watching], InputKind.AlertStanding, input => input.HasOpenCause, Alert),
        // in Boot and Fault a cause is added or ended and the state stays: "otherwise stay in Fault"
        new(24, Unready, InputKind.DangerConfirmed, input => input.ForOpenEvent, null),
        new(24, Unready, InputKind.AlertRequested, input => input.IsNewRequest, null),
        new(24, Unready, InputKind.AlertCleared, Always, null),
        // in Fault somebody noticed is written down as an event that waits, and the state stays
        new(25, [Fault], InputKind.PresenceSensed, Always, null),
        // somebody new, while the camera is busy with an earlier visit or its parts are being checked, is written down
        // as an event that waits, and the state stays
        new(26, [Boot, .. Busy], InputKind.PresenceSensed, input => input.IsNewVisit, null)
    ];

    /// <summary>Finds the row this input takes from this state, if there is one.</summary>
    public static bool TryFind(
        OperatingState state, StateInput input, [NotNullWhen(true)] out Transition? transition)
    {
        var row = Rows.FirstOrDefault(row => row.Takes(state, input));
        transition = row is null ? null : new Transition(row.Number, state, row.To ?? state);
        return transition is not null;
    }

    /// <summary>A row with no guard: its input alone is enough.</summary>
    private static bool Always(StateInput input) => true;

    /// <summary>
    /// One row: the states it leaves, its input, its guard, and the state it enters, or none when it keeps the state
    /// it leaves.
    /// </summary>
    private sealed record Row(
        int Number,
        OperatingState[] From,
        InputKind Input,
        Func<StateInput, bool> Guard,
        OperatingState? To)
    {
        /// <summary>The row is taken from this state by this input when its guard is met.</summary>
        public bool Takes(OperatingState state, StateInput input) =>
            From.Contains(state) && input.Kind == Input && Guard(input);
    }
}
