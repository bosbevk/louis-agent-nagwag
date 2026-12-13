using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Storage.Testing;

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

    /// <summary>
    /// A leak that keeps flowing over three passes is found once: noted once and saved once, so no later pass reaches
    /// the second save, which the folder would fail.
    /// </summary>
    [Test]
    public async Task ALeakThatKeepsFlowing_IsNotedAndSavedOnce()
    {
        await DarkAgainAsync();
        _bench.Platform.FailAt(FolderCall.Rename, nth: 2);
        _bench.Hardware.Leak(PretendLightsHardware.ProvisionalLimits.DarkCurrentAmps * 2);

        await _bench.PassAsync(3);

        Assert.Multiple(() =>
        {
            Assert.That(_bench.Journal.Causes.Count(cause => cause == ProtectionCause.LitWhileOff), Is.EqualTo(1));
            Assert.That(_bench.Journal.Causes, Has.No.Member(ProtectionCause.SaveFailed));
            Assert.That(_bench.SavedHistory().Lockout, Is.EqualTo(ProtectionCause.LitWhileOff));
        });
    }

    /// <summary>
    /// Current above the dark limit is a fault on its own, so a read-back that fails in the same pass doesn't delay it.
    /// </summary>
    [Test]
    public async Task ALeakAboveTheDarkLimit_WithAReadBackThatFails_IsStillInhibited()
    {
        var driver = await DarkAgainAsync();
        _bench.Hardware.Leak(PretendLightsHardware.ProvisionalLimits.DarkCurrentAmps * 2);
        _bench.Hardware.Fail(LightsCall.ReadOutput);

        await _bench.PassAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
            Assert.That((await LightsBench.HealthOf(driver)).Reason, Is.EqualTo(PartReason.HardwareFault));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.LitWhileOff));
        });
    }

    /// <summary>
    /// A read-back that hangs is never joined by another: while it still hangs, each pass waits for it within a read's
    /// deadline and starts none of its own, so read-backs never pile up on hardware that doesn't answer.
    /// </summary>
    [Test]
    public async Task AReadBackThatHangs_IsNeverJoinedByAnother()
    {
        var port = new BrokenPort(_bench.Hardware);
        await DarkOverAsync(port);
        var before = port.ReadOutputCalls;
        var held = _bench.Hardware.Hold(LightsCall.ReadOutput);
        _bench.Tick();
        await held.Reached.WaitAsync(LightsBench.Wait);

        // Past the read-back's deadline and three more passes, each of which would find a free read-back.
        _bench.Time.Advance(_bench.Hardware.Limits.ReadDeadline);
        _bench.Tick(3);
        await Task.Delay(TimeSpan.FromMilliseconds(200));
        var calls = port.ReadOutputCalls - before;

        // Let it go, and tick until a pass reads back again, so nothing is left running at the teardown.
        held.Release();
        await LightsBench.EventuallyAsync(() =>
        {
            _bench.Tick();
            return port.ReadOutputCalls - before > 1;
        });

        Assert.That(calls, Is.EqualTo(1));
    }

    /// <summary>
    /// An inhibit that throws on the dark path doesn't end the loop: it is noted once, and the next pass asserts it
    /// again until it holds.
    /// </summary>
    [Test]
    public async Task AnInhibitThatThrowsOnTheDarkPath_IsTriedAgainByTheNextPass()
    {
        var port = new BrokenPort(_bench.Hardware);
        await DarkOverAsync(port);
        port.IsInhibitBroken = true;

        await FailedReadBacksAsync(StalePeriods() + 2);
        var whileBroken = _bench.Hardware.IsInhibited;
        port.IsInhibitBroken = false;
        await _bench.PassAsync();

        Assert.Multiple(() =>
        {
            Assert.That(whileBroken, Is.False);
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
            Assert.That(_bench.Journal.Causes.Count(cause => cause == ProtectionCause.InhibitFailed), Is.EqualTo(1));
        });
    }

    /// <summary>
    /// An inhibit the dark path couldn't assert is still owed once the loop has ended, so the watchdog asserts it
    /// again, though the marker says the lights are off.
    /// </summary>
    [Test]
    public async Task AnInhibitStillOwed_IsAssertedByTheWatchdog_OnceTheLoopHasEnded()
    {
        var port = new BrokenPort(_bench.Hardware);
        await DarkOverAsync(port);
        port.IsInhibitBroken = true;
        await FailedReadBacksAsync(StalePeriods() + 2);

        // The held pass finishes with the inhibit still broken, and the next one throws at its read, ending the loop.
        port.IsReadBroken = true;
        await _bench.SettleAndTickAsync();
        await LightsBench.EventuallyAsync(() => port.BrokenReads > 0);
        port.IsInhibitBroken = false;

        // The throwing pass ran inside the last tick, so the loop has ended; one more tick leaves the stamp fresh,
        // and only the ended loop can make the watchdog retry the owed inhibit.
        _bench.Tick();
        await LightsBench.EventuallyAsync(() => _bench.Hardware.IsInhibited);

        Assert.That(port.BrokenReads, Is.EqualTo(1));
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
    /// Sight lost by a failed read-back holds into the next pass until a read-back answers: while that pass's
    /// read-back is still out, the lights stay unavailable for no response, with no inhibit.
    /// </summary>
    [Test]
    public async Task SightLostByAReadBack_HoldsUntilAReadBackAnswers()
    {
        var driver = await DarkAgainAsync();
        _bench.Hardware.Fail(LightsCall.ReadOutput);
        await _bench.PassAsync();
        var readBack = _bench.Hardware.Hold(LightsCall.ReadOutput);

        _bench.Settle();
        await readBack.Reached.WaitAsync(LightsBench.Wait);

        Assert.Multiple(async () =>
        {
            Assert.That((await LightsBench.HealthOf(driver)).Reason, Is.EqualTo(PartReason.NoResponse));
            Assert.That(_bench.Hardware.IsInhibited, Is.False);
        });
        readBack.Release();
    }

    /// <summary>
    /// A run of failing read-backs short of the stale age notes monitoring lost once, not once a pass.
    /// </summary>
    [Test]
    public async Task ARunOfFailingReadBacks_NotesMonitoringLostOnce()
    {
        await DarkAgainAsync();

        await FailedReadBacksAsync(StalePeriods() - 1);

        Assert.That(_bench.Journal.Causes.Count(cause => cause == ProtectionCause.MonitoringLost), Is.EqualTo(1));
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

    /// <summary>
    /// The driver's limit: with the marker clear and the current unmeasured, a leak past the switch with the board past
    /// the heat trip is held for the weather and nothing more, no inhibit and no lockout saved, since the output reads
    /// back off and the leak's current can't be seen.
    /// </summary>
    [Test]
    public async Task ALeakWithTheCurrentUnmeasured_AndTheBoardPastTheHeatTrip_IsNotInhibited()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        _bench.Hardware.StopMeasuringCurrent();
        _bench.Hardware.Leak(PretendLightsHardware.ProvisionalLimits.DarkCurrentAmps * 2);
        _bench.Hardware.Warm(PretendLightsHardware.ProvisionalLimits.HeatTripCelsius + 10);

        await _bench.PassAsync(2);

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsInhibited, Is.False);
            Assert.That(_bench.SavedHistory().Lockout, Is.Null);
            Assert.That((await LightsBench.HealthOf(driver)).Reason, Is.EqualTo(PartReason.Overheated));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.AmbientHold));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.CurrentUnmeasured));
            Assert.That(_bench.Journal.Causes, Has.No.Member(ProtectionCause.LitWhileOff));
        });
    }

    /// <summary>A dark check that lost its sight shows no response above the current unmeasured.</summary>
    [Test]
    public async Task ALostSight_ShowsAboveTheCurrentUnmeasured()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        _bench.Hardware.StopMeasuringCurrent();
        _bench.Hardware.Fail(LightsCall.ReadOutput);

        await _bench.PassAsync();

        Assert.Multiple(async () =>
        {
            Assert.That((await LightsBench.HealthOf(driver)).Reason, Is.EqualTo(PartReason.NoResponse));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.CurrentUnmeasured));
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

    /// <summary>A driver over this port, its history installed, lit and switched off cleanly.</summary>
    private async Task<InfraredLightsDriver> DarkOverAsync(BrokenPort port)
    {
        await _bench.InstallAsync();
        var driver = _bench.NewDriver(port);
        await driver.QualifyAsync(CancellationToken.None);
        await driver.TurnOnAsync(CancellationToken.None);
        await driver.TurnOffAsync(CancellationToken.None);
        return driver;
    }

    /// <summary>A driver that was lit and switched off cleanly, so the marker is clear again.</summary>
    private async Task<InfraredLightsDriver> DarkAgainAsync()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        await driver.TurnOffAsync(CancellationToken.None);
        return driver;
    }
}
