using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Emulators.Lights;

namespace Nagwag.Devices.Emulators.Tests.Lights;

/// <summary>
/// What every lights hardware keeps, whoever made it: dark when made, dark again after off, readings finite or not
/// measured, limits stated, and an inhibit that keeps the LEDs dark and completes while another call is stuck. It runs
/// on the pretend lights, and a real board joins as a second rig.
/// </summary>
[TestFixture(typeof(PretendLightsRig))]
public sealed class LightsHardwareContract<TRig> where TRig : ILightsRig, new()
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    /// <summary>A hardware just made is dark, and reads back off.</summary>
    [Test]
    public async Task TheOutput_IsOffWhenMade()
    {
        var rig = new TRig();

        var output = await rig.Hardware.ReadOutputAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(output, Is.EqualTo(LightsOutput.Off));
            Assert.That(rig.IsLit, Is.False);
        });
    }

    /// <summary>On, then off, reads back off, and the LEDs are dark.</summary>
    [Test]
    public async Task Off_ReadsBackOff()
    {
        var rig = new TRig();

        await rig.Hardware.SwitchAsync(LightsOutput.On, CancellationToken.None);
        var lit = await rig.Hardware.ReadOutputAsync(CancellationToken.None);
        await rig.Hardware.SwitchAsync(LightsOutput.Off, CancellationToken.None);
        var dark = await rig.Hardware.ReadOutputAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(lit, Is.EqualTo(LightsOutput.On));
            Assert.That(dark, Is.EqualTo(LightsOutput.Off));
            Assert.That(rig.IsLit, Is.False);
        });
    }

    /// <summary>Each reading is a finite number or not measured, lit or dark.</summary>
    [Test]
    public async Task Readings_AreFiniteOrNotMeasured()
    {
        var rig = new TRig();

        var dark = await rig.Hardware.ReadAsync(CancellationToken.None);
        await rig.Hardware.SwitchAsync(LightsOutput.On, CancellationToken.None);
        var lit = await rig.Hardware.ReadAsync(CancellationToken.None);
        await rig.Hardware.SwitchAsync(LightsOutput.Off, CancellationToken.None);

        Assert.That(new[] { dark.CurrentAmps, dark.BoardCelsius, lit.CurrentAmps, lit.BoardCelsius },
            Has.All.Matches<Measurement>(reading => !reading.IsMeasured || double.IsFinite(reading.Value)));
    }

    /// <summary>The hardware states its limits, a clearing temperature below its trip among them.</summary>
    [Test]
    public void Limits_AreStated()
    {
        var limits = new TRig().Hardware.Limits;

        Assert.That(limits.ClearingCelsius, Is.LessThan(limits.HeatTripCelsius));
    }

    /// <summary>
    /// The inhibit may be asserted again and again, and once it is, on reads back off and nothing is lit.
    /// </summary>
    [Test]
    public async Task AfterTheInhibit_OnStaysDark()
    {
        var rig = new TRig();

        rig.Hardware.AssertInhibit();
        rig.Hardware.AssertInhibit();
        await rig.Hardware.SwitchAsync(LightsOutput.On, CancellationToken.None);
        var output = await rig.Hardware.ReadOutputAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(output, Is.EqualTo(LightsOutput.Off));
            Assert.That(rig.IsLit, Is.False);
        });
    }

    /// <summary>
    /// With the LEDs lit and a read stuck, the inhibit still completes and the LEDs go dark, without waiting for the
    /// read.
    /// </summary>
    [Test]
    public async Task TheInhibit_CompletesWhileAReadIsHeld()
    {
        var rig = new TRig();
        await rig.Hardware.SwitchAsync(LightsOutput.On, CancellationToken.None);
        var held = rig.Hold(LightsCall.Read);
        var read = rig.Hardware.ReadAsync(CancellationToken.None);
        await held.Reached.WaitAsync(Wait);

        rig.Hardware.AssertInhibit();
        var darkWhileHeld = !rig.IsLit;
        held.Release();
        await read.WaitAsync(Wait);
        var output = await rig.Hardware.ReadOutputAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(darkWhileHeld, Is.True);
            Assert.That(output, Is.EqualTo(LightsOutput.Off));
        });
    }

    /// <summary>
    /// With a switch on stuck, the inhibit still completes, and when the switch lets go, the LEDs stay dark.
    /// </summary>
    [Test]
    public async Task TheInhibit_CompletesWhileASwitchIsHeld()
    {
        var rig = new TRig();
        var held = rig.Hold(LightsCall.Switch);
        var switching = rig.Hardware.SwitchAsync(LightsOutput.On, CancellationToken.None);
        await held.Reached.WaitAsync(Wait);

        rig.Hardware.AssertInhibit();
        held.Release();
        await switching.WaitAsync(Wait);
        var output = await rig.Hardware.ReadOutputAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(output, Is.EqualTo(LightsOutput.Off));
            Assert.That(rig.IsLit, Is.False);
        });
    }
}
