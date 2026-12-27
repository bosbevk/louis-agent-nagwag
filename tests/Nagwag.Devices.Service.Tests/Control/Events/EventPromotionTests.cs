using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Messages.Events;
using Nagwag.Devices.Service.Messages.Events.Holes;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Control.Events;

/// <summary>
/// How a pending event gets its turn: it stops driving when the camera leaves the driving states, becomes eligible on
/// an Accepted, or a Confirmed after one, while it isn't driving, and is promoted oldest first in Watching, once,
/// with its recorded outcomes fed through the table again in their order.
/// </summary>
public class EventPromotionTests
{
    private LedgerDrive _drive = null!;

    /// <summary>A camera waiting in Watching.</summary>
    [SetUp]
    public void SetUp() => _drive = LedgerDrive.Watching();

    /// <summary>The state's lease goes with the test.</summary>
    [TearDown]
    public void TearDown() => _drive.Dispose();

    /// <summary>An event stops driving in Recovery, so a wake there opens a new event, and the old one waits.</summary>
    [Test]
    public void AWakeInRecovery_OpensANewEvent_AndTheOldOneWaits()
    {
        var first = WakeAndLoseIt();
        var drivingInRecovery = _drive.Ledger.Driving;

        var second = _drive.Wake();

        Assert.Multiple(() =>
        {
            Assert.That(drivingInRecovery, Is.Null);
            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(_drive.Ledger.Find(first)?.IsFinished, Is.False);
        });
    }

    /// <summary>An Accepted that comes in the event's own Recovery promotes it on the next Watching.</summary>
    [Test]
    public void AnAcceptedInItsOwnRecovery_PromotesItOnTheNextWatching()
    {
        var woken = WakeAndLoseIt();
        _drive.Outcome(woken, OutcomeKind.Accepted);

        _drive.Feed(StateInput.ClearPeriodEnded());

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Verification));
            Assert.That(_drive.Ledger.Driving, Is.EqualTo(woken));
            Assert.That(_drive.Ledger.Find(woken)?.IsEligible, Is.False);
        });
    }

    /// <summary>An Accepted for a pending event while the camera waits in Watching promotes it at once.</summary>
    [Test]
    public void AnAcceptedWhileWatching_PromotesAtOnce()
    {
        var woken = WakeAndLoseIt();
        _drive.Feed(StateInput.ClearPeriodEnded());

        _drive.Outcome(woken, OutcomeKind.Accepted);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Verification));
            Assert.That(_drive.Ledger.Driving, Is.EqualTo(woken));
        });
    }

    /// <summary>
    /// An event accepted and confirmed while another drove is promoted once the camera is back in Watching, and its
    /// outcomes, fed again in order, take it on to Tracking.
    /// </summary>
    [Test]
    public void AnEventAcceptedAndConfirmedWhilePending_ReachesTracking()
    {
        var first = WakeAndLoseIt();
        _drive.Wake();
        _drive.Outcome(first, OutcomeKind.Accepted);
        _drive.Outcome(first, OutcomeKind.Confirmed);

        _drive.Feed(StateInput.PresenceGone(drivingEventAccepted: false));
        _drive.Feed(StateInput.ClearPeriodEnded());

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Tracking));
            Assert.That(_drive.Ledger.Driving, Is.EqualTo(first));
        });
    }

    /// <summary>
    /// A NotConfirmed after an Accepted is fed again in order too, and takes the camera back to Recovery.
    /// </summary>
    [Test]
    public void ANotConfirmedAfterAnAccepted_IsReplayedInOrder()
    {
        var woken = WakeAndLoseIt();
        _drive.Outcome(woken, OutcomeKind.Accepted);
        _drive.Outcome(woken, OutcomeKind.NotConfirmed);

        _drive.Feed(StateInput.ClearPeriodEnded());

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Recovery));
            Assert.That(_drive.Ledger.Driving, Is.Null);
        });
    }

    /// <summary>Two eligible events go oldest first, by the order their records were opened.</summary>
    [Test]
    public void TwoEligibleEvents_GoOldestFirst()
    {
        var older = WakeAndLoseIt();
        var newer = _drive.Wake();
        _drive.Feed(StateInput.PresenceGone(drivingEventAccepted: false));
        _drive.Outcome(newer, OutcomeKind.Accepted);
        _drive.Outcome(older, OutcomeKind.Accepted);

        _drive.Feed(StateInput.ClearPeriodEnded());

        Assert.Multiple(() =>
        {
            Assert.That(_drive.Ledger.Driving, Is.EqualTo(older));
            Assert.That(_drive.Ledger.Find(newer)?.IsEligible, Is.True);
        });
    }

    /// <summary>A promoted event that is let go again, with no new outcome, is never promoted a second time.</summary>
    [Test]
    public void APromotedEvent_IsNotPromotedAgain_WithNoNewOutcome()
    {
        var woken = WakeAndLoseIt();
        _drive.Outcome(woken, OutcomeKind.Accepted);
        _drive.Feed(StateInput.ClearPeriodEnded());
        _drive.Outcome(woken, OutcomeKind.NotConfirmed);

        _drive.Feed(StateInput.ClearPeriodEnded());

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Watching));
            Assert.That(_drive.Ledger.Driving, Is.Null);
        });
    }

    /// <summary>
    /// A pending event with no outcome since it stopped driving, or a NotConfirmed alone, waits in Watching.
    /// </summary>
    [Test]
    public void APendingEventWithNoAccepted_IsNeverPromoted()
    {
        var quiet = WakeAndLoseIt();
        var rejected = _drive.Wake();
        _drive.Feed(StateInput.PresenceGone(drivingEventAccepted: false));
        _drive.Outcome(rejected, OutcomeKind.NotConfirmed);

        _drive.Feed(StateInput.ClearPeriodEnded());

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Watching));
            Assert.That(_drive.Ledger.Find(quiet)?.IsEligible, Is.False);
            Assert.That(_drive.Ledger.Find(rejected)?.IsEligible, Is.False);
        });
    }

    /// <summary>
    /// A Confirmed with no Accepted before it is an invalid sequence: logged, never written, never eligible.
    /// </summary>
    [Test]
    public void AConfirmedWithNoAccepted_IsAnInvalidSequence()
    {
        var woken = WakeAndLoseIt();
        var invalid = new ConfirmedBeforeAcceptedHoles(woken.ToString());

        _drive.Outcome(woken, OutcomeKind.Confirmed);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.Ledger.Find(woken)?.Outcomes, Is.Empty);
            Assert.That(_drive.Ledger.Find(woken)?.IsEligible, Is.False);
            Assert.That(_drive.Logger.Lines.Select(line => line.Text),
                Does.Contain(MessageText.Format(EventLedgerMessage.ConfirmedBeforeAccepted, invalid)));
        });
    }

    /// <summary>A finished event is never promoted, even one that was eligible.</summary>
    [Test]
    public void AFinishedEvent_IsNeverPromoted()
    {
        var woken = WakeAndLoseIt();
        _drive.Outcome(woken, OutcomeKind.Accepted);

        _drive.Outcome(woken, OutcomeKind.Finished);
        _drive.Feed(StateInput.ClearPeriodEnded());

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Watching));
            Assert.That(_drive.Ledger.Find(woken)?.IsEligible, Is.False);
        });
    }

    /// <summary>
    /// An Accepted that comes while the camera is in Fault makes the event eligible once it is back in Watching.
    /// </summary>
    [Test]
    public void AnAcceptedDuringFault_PromotesTheEventBackInWatching()
    {
        var woken = _drive.Wake();
        _drive.Feed(StateInput.RequiredLost(afterFirstCheck: true));
        _drive.Outcome(woken, OutcomeKind.Accepted);

        _drive.Feed(StateInput.FaultCleared());
        _drive.Feed(StateInput.PartsReady(afterFirstCheck: true));

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Verification));
            Assert.That(_drive.Ledger.Driving, Is.EqualTo(woken));
        });
    }

    /// <summary>
    /// The ledger offers its pending event on entering Watching, but a wake taken first leaves that event eligible,
    /// for the next Watching.
    /// </summary>
    [Test]
    public void AnOfferAWakeBeatsTo_LeavesTheEventEligible()
    {
        var woken = WakeAndLoseIt();
        _drive.Outcome(woken, OutcomeKind.Accepted);
        var toWatching = new Transition(16, OperatingState.Recovery, OperatingState.Watching);
        var toDetection = new Transition(3, OperatingState.Watching, OperatingState.Detection);

        var sighting = new Sighting(ControllerRig.NineAtNight, [DevicePart.Radar], Visit: 2);

        var offered = _drive.Ledger.Follow(StateInput.ClearPeriodEnded(), toWatching, sighting: null);
        _drive.Ledger.Follow(StateInput.PresenceSensed(isNewVisit: true), toDetection, sighting);

        Assert.Multiple(() =>
        {
            Assert.That(offered, Is.EqualTo(new[] { StateInput.PendingWaiting(isEligible: true) }));
            Assert.That(_drive.Ledger.Driving, Is.Not.EqualTo(woken));
            Assert.That(_drive.Ledger.Find(woken)?.IsEligible, Is.True);
        });
    }

    /// <summary>A danger for a pending event goes straight to Alert, never waiting for its turn.</summary>
    [Test]
    public void ADangerForAPendingEvent_GoesStraightToAlert()
    {
        var woken = WakeAndLoseIt();

        _drive.Outcome(woken, OutcomeKind.DangerConfirmed);

        Assert.That(_drive.State, Is.EqualTo(OperatingState.Alert));
    }

    /// <summary>
    /// Someone is sensed and then lost before any outcome, so the camera is in Recovery and the event waits.
    /// </summary>
    private DeviceEventId WakeAndLoseIt()
    {
        var woken = _drive.Wake();
        _drive.Feed(StateInput.PresenceGone(drivingEventAccepted: false));
        return woken;
    }
}
