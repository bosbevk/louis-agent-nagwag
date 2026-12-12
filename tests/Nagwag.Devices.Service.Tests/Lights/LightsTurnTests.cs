using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Service.Lights;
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

        _rig.States.TryChange(StateInput.PresenceSensed(), out _);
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
}
