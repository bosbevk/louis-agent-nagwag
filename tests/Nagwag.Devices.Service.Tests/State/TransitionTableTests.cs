using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.State;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.State;

/// <summary>
/// The camera's twenty-six rows, each with its guard: an input its row allows enters the state the row names, and the
/// same input with its guard unmet, or an input with no row for the state, finds nothing.
/// </summary>
public class TransitionTableTests
{
    /// <summary>The states that keep the alert's causes without acting on them: Boot and Fault.</summary>
    private static readonly OperatingState[] Unready = [Boot, Fault];

    /// <summary>The states a danger or an alert request takes to Alert: every one but Boot, Alert and Fault.</summary>
    private static readonly OperatingState[] Alertable =
        [Watching, Detection, Verification, Tracking, Interaction, Recovery];

    /// <summary>The states a lost required part takes to Fault: every one but Boot and Fault.</summary>
    private static readonly OperatingState[] Faultable =
        [Watching, Detection, Verification, Tracking, Interaction, Alert, Recovery];

    /// <summary>The states that are busy with a visit already, where somebody new is an event that waits.</summary>
    private static readonly OperatingState[] Busy = [Detection, Verification, Tracking, Interaction, Alert];

    /// <summary>
    /// Each row with its guard met: where it starts, what happens, and where it goes. Rows 3, 17 and 25 never ask
    /// whether a visit is new, so they are given one that isn't.
    /// </summary>
    private static IEnumerable<TestCaseData> Rows()
    {
        yield return Row(1, Boot, StateInput.PartsReady(afterFirstCheck: true), Watching);
        yield return Row(2, Boot, StateInput.RequiredLost(afterFirstCheck: true), Fault);
        yield return Row(3, Watching, StateInput.PresenceSensed(isNewVisit: false), Detection);
        yield return Row(4, Watching, StateInput.PendingWaiting(isEligible: true), Detection);
        yield return Row(5, Detection, StateInput.Accepted(forDrivingEvent: true), Verification);
        yield return Row(6, Detection, StateInput.PresenceGone(drivingEventAccepted: false), Recovery);
        yield return Row(7, Verification, StateInput.Confirmed(forDrivingEvent: true), Tracking);
        yield return Row(8, Verification, StateInput.NotConfirmed(forDrivingEvent: true), Recovery);
        yield return Row(9, Tracking, StateInput.TargetInZone(), Interaction);
        yield return Row(10, Tracking, StateInput.PresenceGone(drivingEventAccepted: true), Recovery);
        yield return Row(11, Interaction, StateInput.TargetLeft(), Recovery);
        foreach (var state in Alertable)
            yield return Row(12, state, StateInput.DangerConfirmed(forOpenEvent: true), Alert);
        foreach (var state in Alertable)
            yield return Row(13, state, StateInput.AlertRequested(isNewRequest: true), Alert);
        yield return Row(14, Alert, StateInput.DangerConfirmed(forOpenEvent: true), Alert);
        yield return Row(14, Alert, StateInput.AlertRequested(isNewRequest: true), Alert);
        yield return Row(15, Alert, StateInput.AlertCleared(clearsLastCause: true), Recovery);
        yield return Row(16, Recovery, StateInput.ClearPeriodEnded(), Watching);
        yield return Row(17, Recovery, StateInput.PresenceSensed(isNewVisit: false), Detection);
        foreach (var state in Faultable)
            yield return Row(18, state, StateInput.RequiredLost(afterFirstCheck: true), Fault);
        yield return Row(19, Fault, StateInput.FaultCleared(), Boot);
        yield return Row(20, Alert, StateInput.AlertCleared(clearsLastCause: false), Alert);
        yield return Row(21, Watching, StateInput.WorkFailed(isCurrentGeneration: true), Watching);
        yield return Row(21, Recovery, StateInput.WorkFailed(isCurrentGeneration: true), Recovery);
        yield return Row(22, Watching, StateInput.RetryWork(isCurrentGeneration: true), Watching);
        yield return Row(22, Recovery, StateInput.RetryWork(isCurrentGeneration: true), Recovery);
        yield return Row(23, Watching, StateInput.AlertStanding(hasOpenCause: true), Alert);
        foreach (var state in Unready)
        {
            yield return Row(24, state, StateInput.DangerConfirmed(forOpenEvent: true), state);
            yield return Row(24, state, StateInput.AlertRequested(isNewRequest: true), state);
            yield return Row(24, state, StateInput.AlertCleared(clearsLastCause: true), state);
        }

        yield return Row(25, Fault, StateInput.PresenceSensed(isNewVisit: false), Fault);
        yield return Row(26, Boot, StateInput.PresenceSensed(isNewVisit: true), Boot);
        foreach (var state in Busy)
            yield return Row(26, state, StateInput.PresenceSensed(isNewVisit: true), state);
    }

    /// <summary>A row's own input with its guard unmet: the row is not taken, and no other is.</summary>
    private static IEnumerable<TestCaseData> GuardsUnmet()
    {
        yield return Refused("1, before Boot's first check", Boot, StateInput.PartsReady(afterFirstCheck: false));
        yield return Refused(
            "2, a required part not yet answered in Boot", Boot, StateInput.RequiredLost(afterFirstCheck: false));
        yield return Refused("4, no pending event eligible", Watching, StateInput.PendingWaiting(isEligible: false));
        yield return Refused(
            "5, accepted for another event", Detection, StateInput.Accepted(forDrivingEvent: false));
        yield return Refused(
            "6, presence gone once accepted", Detection, StateInput.PresenceGone(drivingEventAccepted: true));
        yield return Refused(
            "7, confirmed for another event", Verification, StateInput.Confirmed(forDrivingEvent: false));
        yield return Refused(
            "8, not confirmed for another event", Verification, StateInput.NotConfirmed(forDrivingEvent: false));
        yield return Refused(
            "12, danger for no open event", Watching, StateInput.DangerConfirmed(forOpenEvent: false));
        yield return Refused(
            "13, a request seen before", Watching, StateInput.AlertRequested(isNewRequest: false));
        yield return Refused(
            "14, danger in Alert for no open event", Alert, StateInput.DangerConfirmed(forOpenEvent: false));
        yield return Refused(
            "14, a request in Alert seen before", Alert, StateInput.AlertRequested(isNewRequest: false));
        yield return Refused(
            "21, failed work of an older generation", Watching, StateInput.WorkFailed(isCurrentGeneration: false));
        yield return Refused(
            "22, a retry of an older generation", Recovery, StateInput.RetryWork(isCurrentGeneration: false));
        yield return Refused("23, no alert cause open", Watching, StateInput.AlertStanding(hasOpenCause: false));
        yield return Refused(
            "24, danger in Fault for no open event", Fault, StateInput.DangerConfirmed(forOpenEvent: false));
        yield return Refused(
            "24, a request in Boot seen before", Boot, StateInput.AlertRequested(isNewRequest: false));
        yield return Refused(
            "26, the same visit heard again in Boot", Boot, StateInput.PresenceSensed(isNewVisit: false));
        foreach (var state in Busy)
            yield return Refused(
                $"26, the same visit heard again in {state}", state, StateInput.PresenceSensed(isNewVisit: false));
    }

    /// <summary>An input no row takes from the state, its guard's fact met where it has one.</summary>
    private static IEnumerable<TestCaseData> NoRow()
    {
        yield return Refused("a part lost in Fault", Fault, StateInput.RequiredLost(afterFirstCheck: true));
        yield return Refused("an alert standing in Boot", Boot, StateInput.AlertStanding(hasOpenCause: true));
        yield return Refused(
            "an alert standing in Recovery", Recovery, StateInput.AlertStanding(hasOpenCause: true));
        yield return Refused("an alert standing in Alert", Alert, StateInput.AlertStanding(hasOpenCause: true));
        yield return Refused("a clear in Watching", Watching, StateInput.AlertCleared(clearsLastCause: true));
        yield return Refused("parts ready in Watching", Watching, StateInput.PartsReady(afterFirstCheck: true));
        yield return Refused("accepted in Watching", Watching, StateInput.Accepted(forDrivingEvent: true));
        yield return Refused("a fault cleared in Watching", Watching, StateInput.FaultCleared());
        yield return Refused("the target in reach in Detection", Detection, StateInput.TargetInZone());
        yield return Refused("the clear period in Alert", Alert, StateInput.ClearPeriodEnded());
        yield return Refused(
            "failed work in Interaction", Interaction, StateInput.WorkFailed(isCurrentGeneration: true));
        yield return Refused("a retry in Tracking", Tracking, StateInput.RetryWork(isCurrentGeneration: true));
    }

    /// <summary>An input its row allows takes that row, into the state it names.</summary>
    [TestCaseSource(nameof(Rows))]
    public void AnInputItsRowAllows_EntersTheRowsState(
        OperatingState from, StateInput input, int row, OperatingState to)
    {
        var found = TransitionTable.TryFind(from, input, out var transition);

        Assert.That(found, Is.True);
        Assert.That(transition, Is.EqualTo(new Transition(row, from, to)));
    }

    /// <summary>An input whose guard isn't met, or that has no row, finds nothing, so the state stays.</summary>
    [TestCaseSource(nameof(GuardsUnmet))]
    [TestCaseSource(nameof(NoRow))]
    public void AnInputNoRowAllows_FindsNothing(OperatingState from, StateInput input)
    {
        var found = TransitionTable.TryFind(from, input, out var transition);

        Assert.That(found, Is.False);
        Assert.That(transition, Is.Null);
    }

    /// <summary>A row's case, named for the row and the states.</summary>
    private static TestCaseData Row(int row, OperatingState from, StateInput input, OperatingState to) =>
        new TestCaseData(from, input, row, to).SetName($"Row {row}: {from}, {input.Kind}, enters {to}");

    /// <summary>A refused case, named for why.</summary>
    private static TestCaseData Refused(string why, OperatingState from, StateInput input) =>
        new TestCaseData(from, input).SetName($"Refused: {why}");
}
