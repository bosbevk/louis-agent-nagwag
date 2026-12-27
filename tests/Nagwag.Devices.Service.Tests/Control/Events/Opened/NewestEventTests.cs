using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Noticed;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.State;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Control.Events.Opened;

/// <summary>
/// What the ledger tells of the newest event it opened: the sighting that made it, and whether it is the one that
/// drives the camera now.
/// </summary>
public sealed class NewestEventTests
{
    /// <summary>A minute after nine, when the second event of a test is noticed.</summary>
    private static readonly DateTimeOffset AMinuteLater = ControllerRig.NineAtNight.AddMinutes(1);

    private LedgerDrive _drive = null!;

    /// <summary>A camera waiting in Watching.</summary>
    [SetUp]
    public void SetUp() => _drive = LedgerDrive.Watching();

    /// <summary>The state's lease goes with the test.</summary>
    [TearDown]
    public void TearDown() => _drive.Dispose();

    /// <summary>
    /// The event drives the camera in each of the four states it can, and still does once the board has finished it
    /// there: finished is the board's word, not where the camera is.
    /// </summary>
    [TestCase(Detection)]
    [TestCase(Verification)]
    [TestCase(Tracking)]
    [TestCase(Interaction)]
    public void IsDriving_IsYes_WhileTheEventMovesTheEye(OperatingState state)
    {
        var visit = _drive.Wake();
        TakeTo(state, visit);
        var before = _drive.Newest;

        _drive.Outcome(visit, OutcomeKind.Finished);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(state));
            Assert.That(before?.EventId, Is.EqualTo(visit));
            Assert.That(before?.IsDriving, Is.True);
            Assert.That(_drive.Ledger.Find(visit)?.IsFinished, Is.True);
            Assert.That(_drive.Newest?.IsDriving, Is.True);
        });
    }

    /// <summary>No event drives the camera in Alert, not even the one whose own danger brought it there.</summary>
    [Test]
    public void IsDriving_IsNo_InAlert_ThoughTheEventsOwnDangerIsTheCause()
    {
        var visit = _drive.Wake();
        var whileItDrove = _drive.Newest;

        _drive.Outcome(visit, OutcomeKind.DangerConfirmed);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(Alert));
            Assert.That(_drive.Ledger.Causes.Holds(visit), Is.True);
            AssertIsNoLongerDriving(whileItDrove);
        });
    }

    /// <summary>No event drives a camera in Fault.</summary>
    [Test]
    public void IsDriving_IsNo_InFault()
    {
        _drive.Wake();
        var whileItDrove = _drive.Newest;

        _drive.Feed(StateInput.RequiredLost(afterFirstCheck: true));

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(Fault));
            AssertIsNoLongerDriving(whileItDrove);
        });
    }

    /// <summary>
    /// When an older event gets its turn, the newest one stays the newest and doesn't drive. Once it gets a turn of its
    /// own it drives again, the same event as before.
    /// </summary>
    [Test]
    public void AnOlderEventsTurn_IsNo_ForTheNewest_WhichCanBeYesAgain()
    {
        var older = _drive.Wake();
        LoseIt();
        var newest = _drive.Wake(new Sighting(AMinuteLater, [DevicePart.HeatSensor], Visit: 2));
        var whenOpened = _drive.Newest;
        LoseIt();
        _drive.Feed(StateInput.ClearPeriodEnded());

        _drive.Outcome(older, OutcomeKind.Accepted);
        var drivingFirst = _drive.Ledger.Driving;
        var stateThen = _drive.State;
        var whileTheOlderDrives = _drive.Newest;

        _drive.Outcome(older, OutcomeKind.NotConfirmed);
        _drive.Feed(StateInput.ClearPeriodEnded());
        _drive.Outcome(newest, OutcomeKind.Accepted);

        Assert.Multiple(() =>
        {
            Assert.That(whenOpened?.EventId, Is.EqualTo(newest));
            Assert.That(whenOpened?.IsDriving, Is.True);
            Assert.That(drivingFirst, Is.EqualTo(older));
            Assert.That(stateThen, Is.EqualTo(Verification));
            Assert.That(whileTheOlderDrives, Is.EqualTo(whenOpened! with { IsDriving = false }));
            Assert.That(_drive.Ledger.Driving, Is.EqualTo(newest));
            Assert.That(_drive.Newest, Is.EqualTo(whenOpened));
        });
    }

    /// <summary>
    /// A wake that brings no sighting is a fault in our own code: it is refused at once, never opened as an event that
    /// nothing noticed.
    /// </summary>
    [Test]
    public void AWakeWithNoSighting_IsRefused()
    {
        var sensed = StateInput.PresenceSensed(isNewVisit: true);
        var woken = new Transition(3, Watching, Detection);

        Assert.Multiple(() =>
        {
            Assert.That(() => _drive.Ledger.Follow(sensed, woken, sighting: null),
                Throws.ArgumentNullException);
            Assert.That(_drive.Ledger.Driving, Is.Null);
        });
    }

    /// <summary>
    /// Holds that the page still tells of the event as it did while it drove the camera, but for the yes, which is a no
    /// now.
    /// </summary>
    private void AssertIsNoLongerDriving(NoticedEvent? whileItDrove)
    {
        Assert.That(whileItDrove?.IsDriving, Is.True);
        Assert.That(_drive.Newest, Is.EqualTo(whileItDrove! with { IsDriving = false }));
    }

    /// <summary>What was sensed is lost before the board answers, so the camera recovers and the event waits.</summary>
    private void LoseIt() => _drive.Feed(StateInput.PresenceGone(drivingEventAccepted: false));

    /// <summary>Takes the camera from Detection to this driving state with this event.</summary>
    private void TakeTo(OperatingState state, DeviceEventId visit)
    {
        if (state is Verification or Tracking or Interaction)
            _drive.Outcome(visit, OutcomeKind.Accepted);
        if (state is Tracking or Interaction)
            _drive.Outcome(visit, OutcomeKind.Confirmed);
        if (state is Interaction)
            _drive.Feed(StateInput.TargetInZone());
    }
}
