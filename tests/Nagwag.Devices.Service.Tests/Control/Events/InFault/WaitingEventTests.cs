using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.State;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Control.Events.InFault;

/// <summary>
/// An event noticed in Fault waits: it never drives a camera in Fault, and once the camera is back it drives only if
/// the event flow has accepted it. What the board says of it meanwhile is kept.
/// </summary>
public sealed class WaitingEventTests
{
    private LedgerDrive _drive = null!;

    /// <summary>A camera waiting in Watching.</summary>
    [SetUp]
    public void SetUp() => _drive = LedgerDrive.Watching();

    /// <summary>The state's lease goes with the test.</summary>
    [TearDown]
    public void TearDown() => _drive.Dispose();

    /// <summary>One movement in Fault opens one event, which doesn't drive, and the camera stays in Fault.</summary>
    [Test]
    public void AMovementInFault_OpensOneEvent_ThatDoesNotDrive()
    {
        Fail();

        var noticed = Notice();

        Assert.Multiple(() =>
        {
            Assert.That(OpenedEvents.LinesIn(_drive.Logger),
                Is.EqualTo(new[] { OpenedEvents.LineOf(noticed, Fault) }));
            Assert.That(_drive.Ledger.Driving, Is.Null);
            Assert.That(_drive.State, Is.EqualTo(Fault));
        });
    }

    /// <summary>A movement in Watching or in Recovery still opens one event, and that one drives the camera.</summary>
    [TestCase(Watching)]
    [TestCase(Recovery)]
    public void AMovementOutsideFault_StillOpensAnEvent_ThatDrives(OperatingState noticedIn)
    {
        if (noticedIn is Recovery)
        {
            _drive.Wake();
            _drive.Feed(StateInput.PresenceGone(drivingEventAccepted: false));
        }

        var woken = Notice();

        Assert.Multiple(() =>
        {
            Assert.That(OpenedEvents.LinesIn(_drive.Logger)[^1], Is.EqualTo(OpenedEvents.LineOf(woken, noticedIn)));
            Assert.That(_drive.Ledger.Driving, Is.EqualTo(woken));
            Assert.That(_drive.State, Is.EqualTo(Detection));
        });
    }

    /// <summary>
    /// Of three events noticed in Fault, only the one accepted there takes its turn once the camera is back. The older
    /// one and the newer one go on waiting.
    /// </summary>
    [Test]
    public void OnlyTheAcceptedEvent_TakesItsTurn_OnceTheCameraIsBack()
    {
        Fail();
        var first = Notice();
        var second = Notice();
        var third = Notice();
        _drive.Outcome(second, OutcomeKind.Accepted);
        var drivingInFault = _drive.Ledger.Driving;

        ComeBack();

        Assert.Multiple(() =>
        {
            Assert.That(drivingInFault, Is.Null);
            Assert.That(_drive.State, Is.EqualTo(Verification));
            Assert.That(_drive.Ledger.Driving, Is.EqualTo(second));
            Assert.That(_drive.Ledger.Find(first)?.IsEligible, Is.False);
            Assert.That(_drive.Ledger.Find(third)?.IsEligible, Is.False);
        });
    }

    /// <summary>
    /// A danger confirmed in Fault, for an event noticed in Fault, is kept there and takes the camera to Alert once it
    /// is back.
    /// </summary>
    [Test]
    public void ADangerForAnEventFromFault_IsKept_AndBringsAlertOnceTheCameraIsBack()
    {
        Fail();
        var noticed = Notice();

        _drive.Outcome(noticed, OutcomeKind.DangerConfirmed);
        var stateWithTheDanger = _drive.State;
        var isKept = _drive.Ledger.Causes.Holds(noticed);
        ComeBack();

        Assert.Multiple(() =>
        {
            Assert.That(stateWithTheDanger, Is.EqualTo(Fault));
            Assert.That(isKept, Is.True);
            Assert.That(_drive.State, Is.EqualTo(Alert));
            Assert.That(_drive.Ledger.Causes.Focus, Is.EqualTo(noticed));
        });
    }

    /// <summary>
    /// The health page tells of an event from Fault as of any other, with a no for whether it drives, though an event
    /// drove before the fault. The no is the ledger's own too, in Fault, in Boot and back in Watching, until the event
    /// is accepted and takes its turn.
    /// </summary>
    [Test]
    public void TheNewestEvent_IsTheOneFromFault_AndDrivesOnlyOnItsTurn()
    {
        var before = _drive.Wake();
        Fail();
        var later = ControllerRig.NineAtNight.AddMinutes(1);

        var noticed = Notice(new Sighting(later, [DevicePart.HeatSensor], Visit: 2));
        var inFault = Newest();
        _drive.Feed(StateInput.FaultCleared());
        var inBoot = Newest();
        _drive.Feed(StateInput.PartsReady(afterFirstCheck: true));
        var inWatching = Newest();
        _drive.Outcome(noticed, OutcomeKind.Accepted);
        var onItsTurn = Newest();

        var waiting = new NewestAsRead(noticed, later, "HeatSensor", IsDriving: false, Driving: null);
        Assert.Multiple(() =>
        {
            Assert.That(noticed, Is.Not.EqualTo(before));
            Assert.That(inFault, Is.EqualTo(waiting));
            Assert.That(inBoot, Is.EqualTo(waiting));
            Assert.That(inWatching, Is.EqualTo(waiting));
            Assert.That(onItsTurn, Is.EqualTo(waiting with { IsDriving = true, Driving = noticed }));
            Assert.That(_drive.State, Is.EqualTo(Verification));
        });
    }

    /// <summary>A required part is lost, so the camera is in Fault.</summary>
    private void Fail() => _drive.Feed(StateInput.RequiredLost(afterFirstCheck: true));

    /// <summary>The fault clears and Boot's check passes, so the camera is back in Watching.</summary>
    private void ComeBack()
    {
        _drive.Feed(StateInput.FaultCleared());
        _drive.Feed(StateInput.PartsReady(afterFirstCheck: true));
    }

    /// <summary>Somebody is noticed, by the radar when the test doesn't say; answers the event this opened.</summary>
    private DeviceEventId Notice(Sighting? sighting = null)
    {
        var before = OpenedEvents.LinesIn(_drive.Logger).Count;
        _drive.Feed(StateInput.PresenceSensed(isNewVisit: true),
            sighting ?? new Sighting(ControllerRig.NineAtNight, [DevicePart.Radar], Visit: before + 1));

        var lines = OpenedEvents.LinesIn(_drive.Logger);
        Assert.That(lines, Has.Count.EqualTo(before + 1), "The movement opened one event.");
        return OpenedEvents.IdIn(lines[^1]);
    }

    /// <summary>What the page tells of the newest event now, and what the ledger itself holds as driving.</summary>
    private NewestAsRead? Newest() => _drive.Newest is { } noticed
        ? new NewestAsRead(noticed.EventId, noticed.NoticedAtUtc, string.Join(", ", noticed.NoticedBy),
            noticed.IsDriving, _drive.Ledger.Driving)
        : null;

    /// <summary>The newest event as the page tells it, beside the event the ledger holds as driving.</summary>
    private sealed record NewestAsRead(
        DeviceEventId EventId, DateTimeOffset NoticedAtUtc, string NoticedBy, bool IsDriving, DeviceEventId? Driving);
}
