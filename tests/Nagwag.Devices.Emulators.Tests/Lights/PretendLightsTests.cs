using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Emulators.Lights;

namespace Nagwag.Devices.Emulators.Tests.Lights;

/// <summary>
/// The faults only the pretend lights can be given: an output stuck on whatever it is told, and current that flows
/// while it is off, each still darkened by the inhibit; a switch that honours its caller's token; and a hold, one at a
/// time for each kind of call.
/// </summary>
public sealed class PretendLightsTests
{
    /// <summary>How long a test waits for the pretend lights to reach or finish a call.</summary>
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    /// <summary>
    /// A switch asked with a token already cancelled switches nothing, and one with a live token switches.
    /// </summary>
    [Test]
    public async Task ASwitchWithACancelledToken_SwitchesNothing()
    {
        var hardware = new PretendLightsHardware();
        using var givenUp = new CancellationTokenSource();
        await givenUp.CancelAsync();
        var token = givenUp.Token;

        var switching = () => hardware.SwitchAsync(LightsOutput.On, token);

        Assert.That(switching, Throws.InstanceOf<OperationCanceledException>());
        var litAfterCancelled = hardware.IsLit;
        await hardware.SwitchAsync(LightsOutput.On, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(litAfterCancelled, Is.False);
            Assert.That(hardware.IsLit, Is.True);
        });
    }

    /// <summary>
    /// A stuck output stays lit through an off, reads back on and draws its current, until the inhibit.
    /// </summary>
    [Test]
    public async Task AStuckOutput_IgnoresOff_UntilTheInhibit()
    {
        var hardware = new PretendLightsHardware();
        hardware.StickOn();

        await hardware.SwitchAsync(LightsOutput.Off, CancellationToken.None);
        var readBack = await hardware.ReadOutputAsync(CancellationToken.None);
        var reading = await hardware.ReadAsync(CancellationToken.None);
        var litBefore = hardware.IsLit;
        hardware.AssertInhibit();

        Assert.Multiple(() =>
        {
            Assert.That(litBefore, Is.True);
            Assert.That(readBack, Is.EqualTo(LightsOutput.On));
            Assert.That(reading.CurrentAmps.IsAbove(0), Is.True);
            Assert.That(hardware.IsLit, Is.False);
        });
    }

    /// <summary>A leak draws its current while the output is off and reads back off.</summary>
    [Test]
    public async Task ALeak_DrawsWhileOff()
    {
        var hardware = new PretendLightsHardware();
        hardware.Leak(0.3);

        var readBack = await hardware.ReadOutputAsync(CancellationToken.None);
        var reading = await hardware.ReadAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(readBack, Is.EqualTo(LightsOutput.Off));
            Assert.That(reading.CurrentAmps.IsAbove(0.29), Is.True);
            Assert.That(reading.CurrentAmps.IsAbove(0.31), Is.False);
        });
    }

    /// <summary>
    /// A second hold of a kind before the first is reached is refused, and the first still holds the next call of
    /// that kind until it is let go.
    /// </summary>
    [Test]
    public async Task ASecondHoldBeforeTheFirstIsReached_IsRefused()
    {
        var hardware = new PretendLightsHardware();
        var first = hardware.Hold(LightsCall.Read);

        var holdingAgain = () => hardware.Hold(LightsCall.Read);

        Assert.That(holdingAgain, Throws.InvalidOperationException);
        var reading = hardware.ReadAsync(CancellationToken.None);
        await first.Reached.WaitAsync(Wait);
        await Task.Delay(TimeSpan.FromMilliseconds(50));
        var heldByTheFirst = !reading.IsCompleted;
        first.Release();
        await reading.WaitAsync(Wait);
        Assert.That(heldByTheFirst, Is.True);
    }

    /// <summary>
    /// A hold already reached has gone, so the same kind may be held again, and the next call waits on it.
    /// </summary>
    [Test]
    public async Task AHoldAlreadyReached_LetsTheSameKindBeHeldAgain()
    {
        var hardware = new PretendLightsHardware();
        var first = hardware.Hold(LightsCall.Read);
        var reading = hardware.ReadAsync(CancellationToken.None);
        await first.Reached.WaitAsync(Wait);

        var second = hardware.Hold(LightsCall.Read);

        first.Release();
        await reading.WaitAsync(Wait);
        var next = hardware.ReadAsync(CancellationToken.None);
        await second.Reached.WaitAsync(Wait);
        var heldBySecond = !next.IsCompleted;
        second.Release();
        await next.WaitAsync(Wait);
        Assert.That(heldBySecond, Is.True);
    }

    /// <summary>A hold of one kind of call waiting to be reached refuses no hold of another kind.</summary>
    [Test]
    public void AHoldOfOneKind_RefusesNoHoldOfAnother()
    {
        var hardware = new PretendLightsHardware();
        hardware.Hold(LightsCall.Read);

        var holdingASwitch = () => hardware.Hold(LightsCall.Switch);

        Assert.That(holdingASwitch, Throws.Nothing);
    }
}
