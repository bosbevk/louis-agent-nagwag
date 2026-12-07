using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Control.Events;

/// <summary>
/// The alert's causes and its focus, and the three roles an event can have kept apart: a cause of the alert, the
/// alert's focus, and the event that drives the camera.
/// </summary>
public class AlertCausesTests
{
    /// <summary>The first danger keeps the focus; a later one adds its cause without taking it.</summary>
    [Test]
    public void TheFirstDanger_KeepsTheFocus()
    {
        var causes = new AlertCauses();
        var first = DeviceEventId.New();
        var second = DeviceEventId.New();

        causes.AddDanger(first);
        causes.AddDanger(second);

        Assert.Multiple(() =>
        {
            Assert.That(causes.Focus, Is.EqualTo(first));
            Assert.That(causes.Count, Is.EqualTo(2));
        });
    }

    /// <summary>When the focus's cause ends, the oldest danger left takes the focus.</summary>
    [Test]
    public void WhenTheFocusEnds_TheOldestDangerLeftTakesIt()
    {
        var causes = new AlertCauses();
        var first = DeviceEventId.New();
        var second = DeviceEventId.New();
        var third = DeviceEventId.New();
        causes.AddDanger(first);
        causes.AddDanger(second);
        causes.AddDanger(third);

        causes.Release(first);

        Assert.That(causes.Focus, Is.EqualTo(second));
    }

    /// <summary>An authorised request is a cause but never the focus, since it names no event to look at.</summary>
    [Test]
    public void ARequest_IsACause_ButNeverTheFocus()
    {
        var causes = new AlertCauses();
        var request = AlertRequestId.New();
        var danger = DeviceEventId.New();

        causes.Open(request);
        var focusOfTheRequestAlone = causes.Focus;
        causes.AddDanger(danger);

        Assert.Multiple(() =>
        {
            Assert.That(focusOfTheRequestAlone, Is.Null);
            Assert.That(causes.Focus, Is.EqualTo(danger));
            Assert.That(causes.Holds(request), Is.True);
        });
    }

    /// <summary>A danger added twice is one cause.</summary>
    [Test]
    public void ADangerAddedTwice_IsOneCause()
    {
        var causes = new AlertCauses();
        var danger = DeviceEventId.New();

        causes.AddDanger(danger);
        causes.AddDanger(danger);

        Assert.That(causes.Count, Is.EqualTo(1));
    }

    /// <summary>
    /// The driving event that turns dangerous is a cause and the focus once the camera is in Alert, but no longer
    /// drives it.
    /// </summary>
    [Test]
    public void TheDrivingEventTurnedDangerous_IsACauseAndTheFocus_ButDoesntDrive()
    {
        using var drive = LedgerDrive.Watching();
        var woken = drive.Wake();
        drive.Outcome(woken, OutcomeKind.Accepted);
        drive.Outcome(woken, OutcomeKind.Confirmed);

        drive.Outcome(woken, OutcomeKind.DangerConfirmed);

        Assert.Multiple(() =>
        {
            Assert.That(drive.State, Is.EqualTo(OperatingState.Alert));
            Assert.That(drive.Ledger.Driving, Is.Null);
            Assert.That(drive.Ledger.Causes.Holds(woken), Is.True);
            Assert.That(drive.Ledger.Causes.Focus, Is.EqualTo(woken));
        });
    }

    /// <summary>
    /// A pending event's danger takes the focus while another event was driving: the one it interrupted stops
    /// driving and is no cause, and the dangerous one is a cause and the focus without ever driving.
    /// </summary>
    [Test]
    public void APendingEventsDanger_IsTheFocus_AndTheEventItInterruptedIsNoCause()
    {
        using var drive = LedgerDrive.Watching();
        var pending = drive.Wake();
        drive.Feed(StateInput.PresenceGone(drivingEventAccepted: false));
        var driving = drive.Wake();

        drive.Outcome(pending, OutcomeKind.DangerConfirmed);

        Assert.Multiple(() =>
        {
            Assert.That(drive.State, Is.EqualTo(OperatingState.Alert));
            Assert.That(drive.Ledger.Driving, Is.Null);
            Assert.That(drive.Ledger.Causes.Focus, Is.EqualTo(pending));
            Assert.That(drive.Ledger.Causes.Holds(driving), Is.False);
        });
    }

    /// <summary>
    /// A finished event that still drives keeps driving until the camera's own states let it go, and is no cause.
    /// </summary>
    [Test]
    public void AFinishedEventThatDrives_KeepsDriving_UntilTheCameraLetsItGo()
    {
        using var drive = LedgerDrive.Watching();
        var woken = drive.Wake();
        drive.Outcome(woken, OutcomeKind.Accepted);
        drive.Outcome(woken, OutcomeKind.Confirmed);
        drive.Feed(StateInput.TargetInZone());

        drive.Outcome(woken, OutcomeKind.Finished);
        var drivingWhenFinished = drive.Ledger.Driving;
        drive.Feed(StateInput.TargetLeft());

        Assert.Multiple(() =>
        {
            Assert.That(drivingWhenFinished, Is.EqualTo(woken));
            Assert.That(drive.State, Is.EqualTo(OperatingState.Recovery));
            Assert.That(drive.Ledger.Driving, Is.Null);
            Assert.That(drive.Ledger.Causes.Count, Is.Zero);
        });
    }
}
