using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Emulators.Lights;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Protection;

/// <summary>
/// While the lights are meant to be dark, each pass of the loop checks that they are: an output that reads back on,
/// or draws more than a dark output may, is a fault of the hardware, inhibited at once and locked out.
/// </summary>
public sealed class DarkTests
{
    private LightsBench _bench = null!;

    /// <summary>A fresh bench for each test.</summary>
    [SetUp]
    public void MakeTheBench() => _bench = new LightsBench();

    /// <summary>Lets the held pass go, and takes the bench away again.</summary>
    [TearDown]
    public void RemoveTheBench()
    {
        _bench.Settle();
        _bench.Dispose();
    }

    /// <summary>
    /// An output stuck on after a clean off is found on the next pass: inhibited, a fault of the hardware, noted
    /// once, counted as no trip, and saved as a lockout.
    /// </summary>
    [Test]
    public async Task AnOutputStuckOn_AfterACleanOff_IsInhibitedOnTheLoop()
    {
        var driver = await DarkAgainAsync();
        _bench.Hardware.StickOn();

        await _bench.PassAsync(2);

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That((await LightsBench.HealthOf(driver)).Reason, Is.EqualTo(PartReason.HardwareFault));
            Assert.That(_bench.Journal.Causes.Count(cause => cause == ProtectionCause.LitWhileOff), Is.EqualTo(1));
            Assert.That(_bench.SavedHistory().Trips, Is.Empty);
            Assert.That(_bench.SavedHistory().Lockout, Is.EqualTo(ProtectionCause.LitWhileOff));
        });
    }

    /// <summary>The lockout it saved holds at the next start.</summary>
    [Test]
    public async Task TheLockoutItSaved_HoldsAtTheNextStart()
    {
        var driver = await DarkAgainAsync();
        _bench.Hardware.StickOn();
        await _bench.PassAsync();

        var next = await _bench.RestartAsync(driver);

        Assert.That((await LightsBench.HealthOf(next)).Reason, Is.EqualTo(PartReason.ProtectionLockout));
    }

    /// <summary>With no history to save to, a stuck output is still inhibited.</summary>
    [Test]
    public async Task WithNoHistory_AStuckOutputIsStillInhibited()
    {
        await _bench.NewDriver().QualifyAsync(CancellationToken.None);
        _bench.Hardware.StickOn();

        await _bench.PassAsync();

        Assert.That(_bench.Hardware.IsInhibited, Is.True);
    }

    /// <summary>Current above the dark limit while the output reads back off is found the same way.</summary>
    [Test]
    public async Task ALeakAboveTheDarkLimit_IsInhibited()
    {
        var driver = await DarkAgainAsync();
        _bench.Hardware.Leak(PretendLightsHardware.ProvisionalLimits.DarkCurrentAmps * 2);

        await _bench.PassAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
            Assert.That((await LightsBench.HealthOf(driver)).Reason, Is.EqualTo(PartReason.HardwareFault));
        });
    }

    /// <summary>Current at the dark limit is a dark output's own, and changes nothing.</summary>
    [Test]
    public async Task ALeakAtTheDarkLimit_ChangesNothing()
    {
        var driver = await DarkAgainAsync();
        _bench.Hardware.Leak(PretendLightsHardware.ProvisionalLimits.DarkCurrentAmps);

        await _bench.PassAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsInhibited, Is.False);
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
        });
    }

    /// <summary>
    /// A read-back that fails while the lights are dark loses sight of them, refusing on, but asserts no inhibit.
    /// </summary>
    [Test]
    public async Task AReadBackThatFailsOnceWhileDark_LosesMonitoring_WithNoInhibit()
    {
        var driver = await DarkAgainAsync();
        _bench.Hardware.Fail(LightsCall.ReadOutput);

        await _bench.PassAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsInhibited, Is.False);
            Assert.That((await LightsBench.HealthOf(driver)).Reason, Is.EqualTo(PartReason.NoResponse));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.MonitoringLost));
        });
    }

    /// <summary>
    /// Read-backs that keep failing while the lights are dark, for longer than the stale age, assert the inhibit, so a
    /// bus that is really gone fails closed.
    /// </summary>
    [Test]
    public async Task ReadBacksThatKeepFailingPastTheStaleAge_AssertTheInhibit()
    {
        var driver = await DarkAgainAsync();

        await FailedReadBacksAsync(StalePeriods() + 2);

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
            Assert.That((await LightsBench.HealthOf(driver)).Condition, Is.EqualTo(PartCondition.Unavailable));
        });
    }

    /// <summary>
    /// Read-backs that fail for less than the stale age, then answer, assert no inhibit, and the next failures start
    /// the count again.
    /// </summary>
    [Test]
    public async Task ReadBacksThatRecoverInTime_AssertNoInhibit_AndStartTheCountAgain()
    {
        var driver = await DarkAgainAsync();

        await FailedReadBacksAsync(StalePeriods() - 1);
        await _bench.PassAsync();
        await FailedReadBacksAsync(StalePeriods() - 1);
        await _bench.PassAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsInhibited, Is.False);
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
        });
    }

    /// <summary>Runs passes whose output read-back fails, one after another.</summary>
    private async Task FailedReadBacksAsync(int passes)
    {
        for (var pass = 0; pass < passes; pass++)
        {
            _bench.Hardware.Fail(LightsCall.ReadOutput);
            await _bench.PassAsync();
        }
    }

    /// <summary>The whole sampling periods in the stale age.</summary>
    private int StalePeriods() => (int)(_bench.Hardware.Limits.StaleAge / _bench.Hardware.Limits.SamplingPeriod);

    /// <summary>A driver that was lit and switched off cleanly, so the marker is clear again.</summary>
    private async Task<InfraredLightsDriver> DarkAgainAsync()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        await driver.TurnOffAsync(CancellationToken.None);
        return driver;
    }
}
