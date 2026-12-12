using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Emulators.Lights;

namespace Nagwag.Devices.Emulators.Tests.Lights;

/// <summary>
/// The faults only the pretend lights can be given: an output stuck on whatever it is told, and current that flows
/// while it is off, each still darkened by the inhibit.
/// </summary>
public sealed class PretendLightsTests
{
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
}
