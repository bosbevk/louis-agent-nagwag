using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes;
using Nagwag.Devices.Service.State;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control;

/// <summary>
/// The camera's controller reads every input from one queue and runs each change to its end. It does nothing before
/// the service's start signal opens, runs Boot's check, walks the states on the sensors, the event flow, the clock and
/// the health register, drops its own inputs that come from a state it already left, and reads on through a lost flow.
/// </summary>
public class CameraControllerTests
{
    private ControllerRig _rig = null!;

    /// <summary>A test's own controller, fresh each time.</summary>
    [SetUp]
    public void SetUp() => _rig = new ControllerRig();

    /// <summary>Stops the controller and lets its parts go.</summary>
    [TearDown]
    public async Task TearDown() => await _rig.DisposeAsync();

    /// <summary>Until the start signal opens, the camera stays in Boot and no part is checked.</summary>
    [Test]
    public async Task BeforeTheSignalOpens_NothingIsChecked()
    {
        await _rig.StartAsync();

        await _rig.PassTimeAsync(TimeSpan.FromSeconds(2));

        Assert.Multiple(() =>
        {
            Assert.That(_rig.States.Current, Is.EqualTo(Boot));
            Assert.That(ConditionOf(DevicePart.CameraModule), Is.EqualTo(PartCondition.Unavailable));
        });
    }

    /// <summary>Once it opens, Boot's check finds every part ok, and the camera watches.</summary>
    [Test]
    public async Task OnceTheSignalOpens_BootsCheck_BringsWatching()
    {
        await _rig.StartWatchingAsync();

        Assert.That(ConditionOf(DevicePart.CameraModule), Is.EqualTo(PartCondition.Ok));
    }

    /// <summary>A service stopped while the controller waits for its signal ends the controller cleanly.</summary>
    [Test]
    public async Task StoppedWhileWaiting_TheControllerEndsCleanly()
    {
        await _rig.StartAsync();

        await _rig.DisposeAsync();

        Assert.That(_rig.Running?.Status, Is.EqualTo(TaskStatus.RanToCompletion));
    }

    /// <summary>
    /// The camera walks a visit on its real inputs: someone sensed, accepted, confirmed, close enough to speak to,
    /// gone for the window, and Recovery's clear period.
    /// </summary>
    [Test]
    public async Task AVisit_WalksTheStates_OnTheirRealInputs()
    {
        await _rig.StartWatchingAsync();

        var visit = await _rig.WakeAsync(Radar(4));
        await OutcomeUntilAsync(visit, OutcomeKind.Accepted, Verification);
        await OutcomeUntilAsync(visit, OutcomeKind.Confirmed, Tracking);
        await _rig.SenseUntilAsync(Radar(2), Interaction);
        var leaving = await _rig.SenseUntilAsync(Nobody(), Recovery);
        var clearing = await _rig.PassTimeUntilAsync(Watching, TimeSpan.FromSeconds(60));

        Assert.Multiple(() =>
        {
            Assert.That(leaving, Is.InRange(TimeSpan.FromSeconds(9.5), TimeSpan.FromSeconds(11)));
            Assert.That(clearing, Is.InRange(TimeSpan.FromSeconds(29.5), TimeSpan.FromSeconds(31)));
        });
    }

    /// <summary>Nobody sensed for the window before the event was accepted ends Detection in Recovery.</summary>
    [Test]
    public async Task NobodyForTheWindow_BeforeAcceptance_EndsDetection()
    {
        await _rig.StartWatchingAsync();
        await _rig.SenseUntilAsync(Radar(4), Detection);

        var gone = await _rig.SenseUntilAsync(Nobody(), Recovery);

        Assert.That(gone, Is.InRange(TimeSpan.FromSeconds(9.5), TimeSpan.FromSeconds(11)));
    }

    /// <summary>
    /// An input the controller's own work made in a state it has left is dropped, saying so at debug, and one made in
    /// the state now moves the camera.
    /// </summary>
    [Test]
    public async Task AnInputFromAStateLeft_IsDropped_AndOneOfTheStateNowCounts()
    {
        await _rig.StartWatchingAsync();
        var inWatching = _rig.States.Ticket;
        await _rig.SenseUntilAsync(Radar(4), Detection);
        await _rig.SenseUntilAsync(Nobody(), Recovery);
        var inRecovery = _rig.States.Ticket;

        _rig.Queue.Write(new ControlInput.Made(StateInput.ClearPeriodEnded(), inWatching));
        _rig.Queue.Write(new ControlInput.Made(StateInput.ClearPeriodEnded(), inRecovery));
        await _rig.UntilAsync(Watching);

        var dropped = new StaleInputDroppedHoles(InputKind.ClearPeriodEnded, inWatching.Generation,
            inRecovery.Generation);
        var droppedLine = (LogLevel.Debug, MessageText.Format(ControllerMessage.StaleInputDropped, dropped));
        Assert.That(_rig.Logger.Lines, Does.Contain(droppedLine));
    }

    /// <summary>An input the state has no row for changes nothing, and says so at information.</summary>
    [Test]
    public async Task AnInputWithNoRow_ChangesNothing_AndSaysSo()
    {
        await _rig.StartWatchingAsync();

        _rig.Queue.Write(new ControlInput.Made(StateInput.TargetLeft(), _rig.States.Ticket));
        await _rig.ReadForAsync(Nobody(), TimeSpan.FromSeconds(1));
        await _rig.SettleAsync();

        var refused = new InputRefusedHoles(Watching, InputKind.TargetLeft);
        var refusedLine = (LogLevel.Information, MessageText.Format(ControllerMessage.InputRefused, refused));
        Assert.Multiple(() =>
        {
            Assert.That(_rig.States.Current, Is.EqualTo(Watching));
            Assert.That(_rig.Logger.Lines, Does.Contain(refusedLine));
        });
    }

    /// <summary>Boot's check announces the camera ready too, and that announcement changes nothing more.</summary>
    [Test]
    public async Task BootsOwnAnnouncement_IsNotHeardTwice()
    {
        await _rig.StartWatchingAsync();

        await _rig.ReadForAsync(Nobody(), TimeSpan.FromSeconds(1));
        await _rig.SettleAsync();

        var cleared = new InputRefusedHoles(Watching, InputKind.FaultCleared);
        var clearedLine = (LogLevel.Information, MessageText.Format(ControllerMessage.InputRefused, cleared));
        Assert.That(_rig.Logger.Lines, Does.Not.Contain(clearedLine));
    }

    /// <summary>
    /// A readiness heard out of order is dropped: once the controller has read a newer one, an older one saying the
    /// camera is lost can't take it to Fault.
    /// </summary>
    [Test]
    public async Task AnOlderReadiness_HeardAfterANewerOne_IsDropped()
    {
        await _rig.StartWatchingAsync();

        _rig.Queue.Write(new ControlInput.HealthChanged(new HealthRegister.ReadinessReport(Readiness.Ready, 51)));
        _rig.Queue.Write(new ControlInput.HealthChanged(new HealthRegister.ReadinessReport(Readiness.Lost, 50)));
        await _rig.ReadForAsync(Nobody(), TimeSpan.FromSeconds(1));
        await _rig.SettleAsync();

        Assert.That(_rig.States.Current, Is.EqualTo(Watching));
    }

    /// <summary>
    /// Boot's check fences a readiness older than it still waiting in the queue: lost, it changes nothing.
    /// </summary>
    [Test]
    public async Task AReadinessOlderThanBootsCheck_IsDropped()
    {
        await _rig.StartWatchingAsync();

        _rig.Queue.Write(new ControlInput.HealthChanged(new HealthRegister.ReadinessReport(Readiness.Lost, 0)));
        await _rig.ReadForAsync(Nobody(), TimeSpan.FromSeconds(1));
        await _rig.SettleAsync();

        Assert.That(_rig.States.Current, Is.EqualTo(Watching));
    }

    /// <summary>
    /// A required part lost brings Fault; a danger confirmed meanwhile is kept, not dropped; and once the parts are
    /// back, Boot's check runs again, and the camera goes from Watching straight to Alert.
    /// </summary>
    [Test]
    public async Task ADangerInFault_IsKept_AndBringsAlertOnceThePartsAreBack()
    {
        await _rig.StartWatchingAsync();
        var visit = await _rig.WakeAsync(Radar(4));

        _rig.Register.MarkDown(DevicePart.CameraModule, PartReason.NoResponse);
        await _rig.UntilAsync(Fault);
        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.DangerConfirmed));
        await _rig.ReadForAsync(Radar(4), TimeSpan.FromSeconds(1));
        await UntilAsync(() => _rig.Ledger.Causes.Holds(visit), "The danger confirmed in Fault");
        await _rig.SettleAsync();
        var heldInFault = _rig.States.Current;
        await _rig.Register.RefreshAsync(CancellationToken.None);

        await _rig.UntilAsync(Alert);
        Assert.That(heldInFault, Is.EqualTo(Fault));
    }

    /// <summary>
    /// An alert request the board sends while the flow's connection is lost isn't lost with it: the flow opens again
    /// once, no sooner than a second later, and the camera reads it and enters Alert.
    /// </summary>
    [Test]
    public async Task AnAlertSentWhileTheFlowIsDown_BringsAlert_OnceItOpensAgain()
    {
        await _rig.StartWatchingAsync();

        _rig.Flow.Drop();
        _rig.Flow.Send(new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Request));
        var waited = await _rig.PassTimeUntilAsync(Alert, TimeSpan.FromSeconds(5));

        // The rig's clock runs on while a slow machine catches up, so the time is held only from below; the one
        // reopening, not the second try two seconds on, is what the attempts hold.
        Assert.Multiple(() =>
        {
            Assert.That(waited, Is.GreaterThanOrEqualTo(TimeSpan.FromSeconds(1)));
            Assert.That(_rig.Flow.Attempts, Is.EqualTo(2));
        });
    }

    /// <summary>
    /// A wake sent while the controller is still leaving a visit for Recovery waits for the new visit's event, never
    /// answering with the old one the ledger hasn't let go of yet.
    /// </summary>
    [Test]
    public async Task AWakeWhileAVisitIsStillEnding_WaitsForTheNewEvent()
    {
        await _rig.StartWatchingAsync();
        var visit = await _rig.VerifyAsync();
        // Verification's lease holds the controller inside its change to Recovery: the state already reads Recovery,
        // and the ledger hasn't followed yet. The hold is let go before the gate, since letting it go waits for a
        // callback still running.
        using var gate = new ManualResetEventSlim();
        await using var hold = _rig.States.Ticket.Lease.Register(() => gate.Wait(TimeSpan.FromSeconds(10)));

        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.NotConfirmed));
        await _rig.UntilAsync(Recovery);
        var waking = _rig.WakeAsync();
        await Task.Delay(TimeSpan.FromMilliseconds(200));
        var answeredWhileHeld = waking.IsCompleted;
        gate.Set();
        var woken = await waking;

        Assert.Multiple(() =>
        {
            Assert.That(answeredWhileHeld, Is.False);
            Assert.That(woken, Is.Not.EqualTo(visit));
            Assert.That(_rig.States.Current, Is.EqualTo(Detection));
        });
    }

    /// <summary>The flow brings this outcome for the event, and the camera reaches this state.</summary>
    private Task OutcomeUntilAsync(DeviceEventId visit, OutcomeKind kind, Contract.State.OperatingState state)
    {
        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, kind));
        return _rig.UntilAsync(state);
    }

    /// <summary>One part's condition as the register holds it now.</summary>
    private PartCondition ConditionOf(DevicePart part) =>
        _rig.Register.Parts.Single(health => health.Part == part).Condition;
}
