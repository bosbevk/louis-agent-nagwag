using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.Lights;
using Nagwag.Devices.Service.State;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Lights;

/// <summary>
/// The lights' one turn, over the pretend lights' real driver: a caller's on is lit only while its state is the one it
/// was let in under, a caller's off waits its turn and is never refused for being busy, and only a caller's switch that
/// succeeded is remembered, under the camera's generation once it returned. Each switch that succeeds writes one line,
/// a second off in a row at debug.
/// </summary>
public sealed class LightsTurnTests
{
    private static readonly TimeSpan Patience = LightsRig.Patience;

    private LightsRig _rig = null!;

    /// <summary>The lights qualified and ok, the camera in Boot.</summary>
    [SetUp]
    public async Task SetUp() => _rig = await LightsRig.StartAsync();

    /// <summary>The rig goes with the test.</summary>
    [TearDown]
    public async Task TearDown() => await _rig.DisposeAsync();

    /// <summary>A caller's on whose Verification has ended is refused as cut off, and nothing is lit.</summary>
    [Test]
    public void ACallersOn_WhoseStateEnded_IsNeverLit()
    {
        _rig.WalkTo(Verification);
        var ticket = _rig.States.Ticket;
        _rig.States.TryChange(StateInput.AlertRequested(isNewRequest: true), out _);

        var on = _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.On, ticket, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await on.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
            Assert.That(_rig.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// A caller's on waiting behind an off whose switch is held, its Verification ending while it waits, is refused as
    /// cut off once the turn comes to it, and nothing is lit.
    /// </summary>
    [Test]
    public async Task ACallersOn_WhoseStateEndsWhileItWaits_IsNeverLit()
    {
        _rig.WalkTo(Verification);
        var ticket = _rig.States.Ticket;
        var held = _rig.Hardware.Hold(LightsCall.Switch);
        var off = _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, ticket, CancellationToken.None);
        await held.Reached.WaitAsync(Patience);

        var on = _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.On, ticket, CancellationToken.None);
        _rig.States.TryChange(StateInput.AlertRequested(isNewRequest: true), out _);
        held.Release();
        await off.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await on.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
            Assert.That(_rig.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// A caller's off behind another whose switch is held waits, never refused for being busy, and switches once the
    /// first is done.
    /// </summary>
    [Test]
    public async Task ACallersOff_WaitsItsTurn_AndIsNeverRefusedForBusy()
    {
        _rig.WalkTo(Watching);
        var ticket = _rig.States.Ticket;
        var held = _rig.Hardware.Hold(LightsCall.Switch);
        var first = _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, ticket, CancellationToken.None);
        await held.Reached.WaitAsync(Patience);

        var second = _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, ticket, CancellationToken.None);
        await Task.WhenAny(second, Task.Delay(TimeSpan.FromMilliseconds(100)));
        var waited = !second.IsCompleted;
        held.Release();

        Assert.Multiple(() =>
        {
            Assert.That(waited, Is.True, "the second off didn't wait for the first");
            Assert.That(async () => await first.WaitAsync(Patience), Throws.Nothing);
            Assert.That(async () => await second.WaitAsync(Patience), Throws.Nothing);
        });
    }

    /// <summary>
    /// A caller's off whose switch is held while the camera moves on is remembered under the generation current once
    /// it returned, never the one it was let in under.
    /// </summary>
    [Test]
    public async Task ASuccessfulOff_IsRemembered_UnderTheGenerationCurrentOnceItReturned()
    {
        _rig.WalkTo(Watching);
        var letIn = _rig.States.Ticket;
        var held = _rig.Hardware.Hold(LightsCall.Switch);
        var off = _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, letIn, CancellationToken.None);
        await held.Reached.WaitAsync(Patience);

        _rig.States.TryChange(StateInput.PresenceSensed(isNewVisit: true), out _);
        var returned = _rig.States.Ticket;
        held.Release();
        await off.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(_rig.Turn.CallerSwitchedIn(returned.Generation), Is.True);
            Assert.That(_rig.Turn.CallerSwitchedIn(letIn.Generation), Is.False);
        });
    }

    /// <summary>A caller's off whose output can't be read back fails, and isn't remembered.</summary>
    [Test]
    public void AFailedOff_IsNotRemembered()
    {
        _rig.WalkTo(Watching);
        var ticket = _rig.States.Ticket;
        _rig.Hardware.Fail(LightsCall.ReadOutput);

        var off = _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, ticket, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await off.WaitAsync(Patience), Throws.InstanceOf<PartFailedException>());
            Assert.That(_rig.Turn.CallerSwitchedIn(ticket.Generation), Is.False);
        });
    }

    /// <summary>A caller's off given up on before its turn is cancelled, and isn't remembered.</summary>
    [Test]
    public async Task ACancelledOff_IsNotRemembered()
    {
        _rig.WalkTo(Watching);
        var ticket = _rig.States.Ticket;
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        var off = _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, ticket, cancelled.Token);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await off.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
            Assert.That(_rig.Turn.CallerSwitchedIn(ticket.Generation), Is.False);
        });
    }

    /// <summary>Two offs in a row write the first at information and the second at debug.</summary>
    [Test]
    public async Task ASecondOffInARow_IsWrittenAtDebug()
    {
        _rig.WalkTo(Watching);
        var ticket = _rig.States.Ticket;

        await _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, ticket, CancellationToken.None);
        await _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, ticket, CancellationToken.None);

        Assert.That(_rig.LinesOf<LightsTurn>(),
            Is.EqualTo(new[]
            {
                LightsRig.SwitchLine(LogLevel.Information, LightsOutput.Off),
                LightsRig.SwitchLine(LogLevel.Debug, LightsOutput.Off)
            }));
    }

    /// <summary>
    /// The controller's on, queued behind a caller's off whose switch is held in the same Verification, is held back
    /// once the turn comes to it: nothing is lit, and only the caller's switch is written.
    /// </summary>
    [Test]
    public async Task TheControllersOn_QueuedBehindACallersOff_IsHeldBack()
    {
        _rig.WalkTo(Verification);
        var ticket = _rig.States.Ticket;
        var held = _rig.Hardware.Hold(LightsCall.Switch);
        var off = _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, ticket, CancellationToken.None);
        await held.Reached.WaitAsync(Patience);

        var on = _rig.Turn.TryTurnOnAsync(ticket, CancellationToken.None);
        held.Release();
        await off.WaitAsync(Patience);
        var lit = await on.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(lit, Is.False);
            Assert.That(_rig.Hardware.IsLit, Is.False);
            Assert.That(_rig.LinesOf<LightsTurn>(),
                Is.EqualTo(new[] { LightsRig.SwitchLine(LogLevel.Information, LightsOutput.Off) }));
        });
    }

    /// <summary>
    /// The controller's look at the output, queued behind a caller's off whose switch is held in the same
    /// Verification, answers nothing once the turn comes to it, and writes nothing.
    /// </summary>
    [Test]
    public async Task TheControllersRead_QueuedBehindACallersOff_AnswersNothing()
    {
        _rig.WalkTo(Verification);
        var ticket = _rig.States.Ticket;
        var held = _rig.Hardware.Hold(LightsCall.Switch);
        var off = _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, ticket, CancellationToken.None);
        await held.Reached.WaitAsync(Patience);

        var read = _rig.Turn.TryReadOutputAsync(ticket, CancellationToken.None);
        held.Release();
        await off.WaitAsync(Patience);
        var output = await read.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(output, Is.Null);
            Assert.That(_rig.LinesOf<LightsTurn>(),
                Is.EqualTo(new[] { LightsRig.SwitchLine(LogLevel.Information, LightsOutput.Off) }));
        });
    }

    /// <summary>
    /// The controller's on with no caller's switch in its Verification lights the lights, answers that it did, writes
    /// one line naming the controller, and isn't remembered as a caller's.
    /// </summary>
    [Test]
    public async Task TheControllersOn_WithNoCallersSwitch_Lights()
    {
        _rig.WalkTo(Verification);
        var ticket = _rig.States.Ticket;

        var lit = await _rig.Turn.TryTurnOnAsync(ticket, CancellationToken.None).WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(lit, Is.True);
            Assert.That(_rig.Hardware.IsLit, Is.True);
            Assert.That(_rig.LinesOf<LightsTurn>(),
                Is.EqualTo(new[]
                {
                    LightsRig.SwitchLine(LogLevel.Information, LightsOutput.On, LightsRequester.Controller)
                }));
            Assert.That(_rig.Turn.CallerSwitchedIn(ticket.Generation), Is.False);
        });
    }

    /// <summary>The controller's on whose Verification has ended is cut off, and nothing is lit.</summary>
    [Test]
    public void TheControllersOn_WhoseStateEnded_IsCutOff()
    {
        _rig.WalkTo(Verification);
        var ticket = _rig.States.Ticket;
        _rig.States.TryChange(StateInput.AlertRequested(isNewRequest: true), out _);

        var on = _rig.Turn.TryTurnOnAsync(ticket, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await on.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
            Assert.That(_rig.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>A caller's on after a caller's off in the same Verification still lights the lights.</summary>
    [Test]
    public async Task ACallersOn_AfterACallersOff_StillLights()
    {
        _rig.WalkTo(Verification);
        var ticket = _rig.States.Ticket;

        await _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, ticket, CancellationToken.None);
        await _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.On, ticket, CancellationToken.None);

        Assert.That(_rig.Hardware.IsLit, Is.True);
    }

    /// <summary>Watching's off, asked by the controller after a caller's on, still darkens the lights.</summary>
    [Test]
    public async Task WatchingsOff_AfterACallersSwitch_StillDarkens()
    {
        _rig.WalkTo(Verification);
        var ticket = _rig.States.Ticket;
        await _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.On, ticket, CancellationToken.None);

        await _rig.Turn.SwitchAsync(LightsRequester.Controller, LightsOutput.Off, ticket, CancellationToken.None);

        Assert.That(_rig.Hardware.IsLit, Is.False);
    }

    /// <summary>
    /// A caller's off waiting while the controller's on holds the turn, its switch held, leaves the lights dark once
    /// both are done.
    /// </summary>
    [Test]
    public async Task ACallersOff_WaitingWhileTheControllersOnHoldsTheTurn_LeavesTheLightsDark()
    {
        _rig.WalkTo(Verification);
        var ticket = _rig.States.Ticket;
        var held = _rig.Hardware.Hold(LightsCall.Switch);
        var on = _rig.Turn.TryTurnOnAsync(ticket, CancellationToken.None);
        await held.Reached.WaitAsync(Patience);

        var off = _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, ticket, CancellationToken.None);
        held.Release();
        var lit = await on.WaitAsync(Patience);
        await off.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(lit, Is.True);
            Assert.That(_rig.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// The controller's on asked as a caller's switch is refused as the device's own defect, naming why, and reaches
    /// no driver.
    /// </summary>
    [Test]
    public void TheControllersOn_AskedAsASwitch_IsRefused()
    {
        _rig.WalkTo(Verification);
        var ticket = _rig.States.Ticket;

        var on = _rig.Turn.SwitchAsync(LightsRequester.Controller, LightsOutput.On, ticket, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await on.WaitAsync(Patience),
                Throws.InvalidOperationException.With.Message
                    .EqualTo(MessageText.Template(LightsMessage.ControllerOnAsASwitch)));
            Assert.That(_rig.Hardware.IsLit, Is.False);
            Assert.That(_rig.LinesOf<LightsTurn>(), Is.Empty);
        });
    }

    /// <summary>The controller's look at the output answers on while the lights are lit, and off once dark.</summary>
    [Test]
    public async Task TheControllersRead_AnswersTheOutput()
    {
        _rig.WalkTo(Verification);
        var ticket = _rig.States.Ticket;
        var dark = await _rig.Turn.TryReadOutputAsync(ticket, CancellationToken.None).WaitAsync(Patience);
        await _rig.Turn.TryTurnOnAsync(ticket, CancellationToken.None).WaitAsync(Patience);

        var lit = await _rig.Turn.TryReadOutputAsync(ticket, CancellationToken.None).WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(dark, Is.EqualTo(LightsOutput.Off));
            Assert.That(lit, Is.EqualTo(LightsOutput.On));
        });
    }
}
