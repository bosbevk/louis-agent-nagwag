using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Control.Events;

/// <summary>
/// A hardware fault overrides the camera's state while it lasts, never the alert's causes: they outlive Fault and
/// Boot, a danger or a request that comes then is kept, and back in Watching a cause still open takes the camera to
/// Alert before anything else.
/// </summary>
public class AlertThroughFaultTests
{
    private LedgerDrive _drive = null!;

    /// <summary>A camera waiting in Watching.</summary>
    [SetUp]
    public void SetUp() => _drive = LedgerDrive.Watching();

    /// <summary>The state's lease goes with the test.</summary>
    [TearDown]
    public void TearDown() => _drive.Dispose();

    /// <summary>Alert falling to Fault keeps every cause and the focus.</summary>
    [Test]
    public void AlertFallingToFault_KeepsTheCausesAndTheFocus()
    {
        var woken = _drive.Wake();
        _drive.Outcome(woken, OutcomeKind.DangerConfirmed);
        _drive.Control(AlertRequestId.New(), AlertControlKind.Request);

        _drive.Feed(StateInput.RequiredLost(afterFirstCheck: true));

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Fault));
            Assert.That(_drive.Ledger.Causes.Count, Is.EqualTo(2));
            Assert.That(_drive.Ledger.Causes.Focus, Is.EqualTo(woken));
        });
    }

    /// <summary>
    /// A danger that comes during Fault is a cause while the camera stays in Fault, and takes it to Alert once it is
    /// back in Watching after Boot.
    /// </summary>
    [Test]
    public void ADangerDuringFault_IsKept_AndRestoresAlertAfterBoot()
    {
        var woken = _drive.Wake();
        _drive.Feed(StateInput.RequiredLost(afterFirstCheck: true));

        _drive.Outcome(woken, OutcomeKind.DangerConfirmed);
        var stateWithTheDanger = _drive.State;
        Recover();

        Assert.Multiple(() =>
        {
            Assert.That(stateWithTheDanger, Is.EqualTo(OperatingState.Fault));
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Alert));
            Assert.That(_drive.Ledger.Causes.Focus, Is.EqualTo(woken));
        });
    }

    /// <summary>
    /// A request that comes during Boot is a cause while the camera stays in Boot, and restores Alert.
    /// </summary>
    [Test]
    public void ARequestDuringBoot_IsKept_AndRestoresAlert()
    {
        var request = AlertRequestId.New();
        _drive.Feed(StateInput.RequiredLost(afterFirstCheck: true));
        _drive.Feed(StateInput.FaultCleared());

        _drive.Control(request, AlertControlKind.Request);
        var stateWithTheRequest = _drive.State;
        _drive.Feed(StateInput.PartsReady(afterFirstCheck: true));

        Assert.Multiple(() =>
        {
            Assert.That(stateWithTheRequest, Is.EqualTo(OperatingState.Boot));
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Alert));
            Assert.That(_drive.Ledger.Causes.Holds(request), Is.True);
        });
    }

    /// <summary>A request already cleared is still ignored when it comes during Fault.</summary>
    [Test]
    public void AClosedRequestDuringFault_IsStillIgnored()
    {
        var request = AlertRequestId.New();
        _drive.Control(request, AlertControlKind.Clear);
        _drive.Feed(StateInput.RequiredLost(afterFirstCheck: true));

        _drive.Control(request, AlertControlKind.Request);
        Recover();

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Watching));
            Assert.That(_drive.Ledger.Causes.Count, Is.Zero);
        });
    }

    /// <summary>
    /// Of two causes, one finished during Fault leaves the other, which restores Alert with the focus it moved to.
    /// </summary>
    [Test]
    public void OneOfTwoCausesEndedDuringFault_TheOtherRestoresAlert()
    {
        var first = _drive.Wake();
        _drive.Feed(StateInput.PresenceGone(drivingEventAccepted: false));
        var second = _drive.Wake();
        _drive.Outcome(first, OutcomeKind.DangerConfirmed);
        _drive.Outcome(second, OutcomeKind.DangerConfirmed);
        _drive.Feed(StateInput.RequiredLost(afterFirstCheck: true));

        _drive.Outcome(first, OutcomeKind.Finished);
        Recover();

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Alert));
            Assert.That(_drive.Ledger.Causes.Count, Is.EqualTo(1));
            Assert.That(_drive.Ledger.Causes.Focus, Is.EqualTo(second));
        });
    }

    /// <summary>The only danger finished during Fault leaves no cause, and the camera goes on watching.</summary>
    [Test]
    public void TheOnlyDangerFinishedDuringFault_LeavesWatching()
    {
        var woken = _drive.Wake();
        _drive.Outcome(woken, OutcomeKind.DangerConfirmed);
        _drive.Feed(StateInput.RequiredLost(afterFirstCheck: true));

        _drive.Outcome(woken, OutcomeKind.Finished);
        var stateWhenFinished = _drive.State;
        Recover();

        Assert.Multiple(() =>
        {
            Assert.That(stateWhenFinished, Is.EqualTo(OperatingState.Fault));
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Watching));
            Assert.That(_drive.Ledger.Causes.Count, Is.Zero);
        });
    }

    /// <summary>
    /// A cause still open beats an eligible pending event: back in Watching the camera goes to Alert, never to
    /// Detection, and the event keeps its turn for later.
    /// </summary>
    [Test]
    public void AnOpenCause_BeatsAnEligiblePendingEvent()
    {
        var woken = WakeAndLoseIt();
        _drive.Outcome(woken, OutcomeKind.Accepted);
        _drive.Control(AlertRequestId.New(), AlertControlKind.Request);
        _drive.Feed(StateInput.RequiredLost(afterFirstCheck: true));

        Recover();

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Alert));
            Assert.That(_drive.Ledger.Driving, Is.Null);
            Assert.That(_drive.Ledger.Find(woken)?.IsEligible, Is.True);
        });
    }

    /// <summary>
    /// The only request cleared during Fault leaves no cause, so back in Watching the eligible pending event takes its
    /// turn as usual.
    /// </summary>
    [Test]
    public void TheOnlyRequestClearedDuringFault_LetsThePendingEventGoOn()
    {
        var request = AlertRequestId.New();
        var woken = WakeAndLoseIt();
        _drive.Outcome(woken, OutcomeKind.Accepted);
        _drive.Control(request, AlertControlKind.Request);
        _drive.Feed(StateInput.RequiredLost(afterFirstCheck: true));

        _drive.Control(request, AlertControlKind.Clear);
        Recover();

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Verification));
            Assert.That(_drive.Ledger.Driving, Is.EqualTo(woken));
        });
    }

    /// <summary>The fault clears and Boot's check passes, so the camera comes back through Boot to Watching.</summary>
    private void Recover()
    {
        _drive.Feed(StateInput.FaultCleared());
        _drive.Feed(StateInput.PartsReady(afterFirstCheck: true));
    }

    /// <summary>
    /// Someone is sensed and lost before any outcome, so the camera is in Recovery and the event waits.
    /// </summary>
    private DeviceEventId WakeAndLoseIt()
    {
        var woken = _drive.Wake();
        _drive.Feed(StateInput.PresenceGone(drivingEventAccepted: false));
        return woken;
    }
}
