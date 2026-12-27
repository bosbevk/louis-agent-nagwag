using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Control.Events.InFault;

/// <summary>
/// The rows that keep the state, all but somebody noticed in Fault, mean nothing to the ledger: it answers no input,
/// opens no event and writes no line, even with an accepted event that waits for its turn.
/// </summary>
public sealed class KeptStateTests
{
    /// <summary>One input of each kind, its guard's fact met.</summary>
    private static readonly StateInput[] Inputs =
    [
        StateInput.PartsReady(afterFirstCheck: true), StateInput.RequiredLost(afterFirstCheck: true),
        StateInput.FaultCleared(), StateInput.PresenceSensed(isNewVisit: true),
        StateInput.PresenceGone(drivingEventAccepted: false), StateInput.TargetInZone(),
        StateInput.TargetLeft(), StateInput.ClearPeriodEnded(),
        StateInput.PendingWaiting(isEligible: true), StateInput.Accepted(forDrivingEvent: true),
        StateInput.Confirmed(forDrivingEvent: true), StateInput.NotConfirmed(forDrivingEvent: true),
        StateInput.DangerConfirmed(forOpenEvent: true), StateInput.AlertRequested(isNewRequest: true),
        StateInput.AlertCleared(clearsLastCause: true), StateInput.AlertCleared(clearsLastCause: false),
        StateInput.WorkFailed(isCurrentGeneration: true), StateInput.RetryWork(isCurrentGeneration: true),
        StateInput.AlertStanding(hasOpenCause: true)
    ];

    /// <summary>
    /// Every row of the table that keeps the state, in each state it does, but for somebody noticed in Fault.
    /// </summary>
    private static IReadOnlyList<(StateInput Input, Transition Kept)> KeptRows()
    {
        List<(StateInput, Transition)> kept = [];
        foreach (var state in Enum.GetValues<OperatingState>())
            foreach (var input in Inputs)
            {
                var isKept = TransitionTable.TryFind(state, input, out var found) && found.From == found.To;
                if (isKept && (state, input.Kind) != (OperatingState.Fault, InputKind.PresenceSensed))
                    kept.Add((input, found!));
            }

        return kept;
    }

    /// <summary>A case for each of those rows, named for the row and its state.</summary>
    private static IEnumerable<TestCaseData> Cases()
    {
        foreach (var (input, kept) in KeptRows())
        {
            // Boot and Fault keep a clear of either kind, so the name says which one this is.
            var last = input.ClearsLastCause ? " of the last cause" : "";
            yield return new TestCaseData(input, kept)
                .SetName($"Row {kept.Row} keeps {kept.From} and opens nothing: {input.Kind}{last}");
        }
    }

    /// <summary>
    /// After an event accepted in Fault, which waits for its turn, a row that keeps the state gives no input back,
    /// opens nothing and writes nothing.
    /// </summary>
    [TestCaseSource(nameof(Cases))]
    public void ARowThatKeepsTheState_GivesNothing_AndOpensNothing(StateInput input, Transition kept)
    {
        using var drive = LedgerDrive.Watching();
        var visit = drive.Wake();
        drive.Feed(StateInput.RequiredLost(afterFirstCheck: true));
        drive.Outcome(visit, OutcomeKind.Accepted);
        var lines = drive.Logger.Lines.Count;
        var newest = drive.Newest;

        // A sighting comes with it here, so a ledger that would open an event has all it needs to.
        var sighting = new Sighting(ControllerRig.NineAtNight, [DevicePart.Radar], Visit: 2);
        var answered = drive.Ledger.Follow(input, kept, sighting);

        Assert.Multiple(() =>
        {
            Assert.That(answered, Is.Empty);
            Assert.That(drive.Logger.Lines, Has.Count.EqualTo(lines));
            Assert.That(drive.Newest, Is.EqualTo(newest));
            Assert.That(drive.Ledger.Driving, Is.Null);
            Assert.That(drive.Ledger.Find(visit)?.IsEligible, Is.True, "It still waits for its turn.");
        });
    }

    /// <summary>The cases hold each such row, so a new one is looked at by whoever adds it.</summary>
    [Test]
    public void TheCases_HoldEveryRowThatKeepsTheState() =>
        Assert.That(KeptRows().Select(row => row.Kept.Row).Distinct().Order(),
            Is.EqualTo(new[] { 14, 20, 21, 22, 24 }));
}
