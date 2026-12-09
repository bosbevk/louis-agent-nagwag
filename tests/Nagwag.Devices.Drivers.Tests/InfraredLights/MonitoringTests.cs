using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.History;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Storage.Testing;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights;

/// <summary>
/// The safety loop and its watchdog: lost monitoring asserts the inhibit at once while the lights may be on, makes them
/// ineligible while off, and on checks for itself, last before it switches, that the loop is still watching.
/// </summary>
public sealed class MonitoringTests
{
    private LightsBench _bench = null!;

    /// <summary>A fresh bench for each test.</summary>
    [SetUp]
    public void MakeTheBench() => _bench = new LightsBench();

    /// <summary>Takes the bench away again.</summary>
    [TearDown]
    public void RemoveTheBench() => _bench.Dispose();

    /// <summary>
    /// With the lights on, a read held past its deadline asserts the inhibit without waiting for the read, and the
    /// lights are unavailable with monitoring lost noted.
    /// </summary>
    [Test]
    public async Task AReadHeldPastItsDeadline_AssertsTheInhibit()
    {
        var driver = await LitAsync();
        var held = _bench.Hardware.Hold(LightsCall.Read);
        _bench.Tick();
        await held.Reached.WaitAsync(LightsBench.Wait);

        _bench.Time.Advance(_bench.Hardware.Limits.ReadDeadline);

        await LightsBench.EventuallyAsync(() => _bench.Hardware.IsInhibited);
        held.Release();
        await ThenLostAsync(driver);
    }

    /// <summary>
    /// A read that hangs is never joined by another: while it hangs, each pass starts no new read and monitoring
    /// stays lost, and once it lets go the next pass reads again.
    /// </summary>
    [Test]
    public async Task AReadThatHangs_IsNeverJoinedByAnother()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        var held = _bench.Hardware.Hold(LightsCall.Read);
        _bench.Tick();
        await held.Reached.WaitAsync(LightsBench.Wait);

        // Past the read's deadline and two more passes, each of which would find a free read on hardware that answers.
        _bench.Time.Advance(_bench.Hardware.Limits.ReadDeadline);
        _bench.Tick(2);
        await Task.Delay(TimeSpan.FromMilliseconds(200));
        var whileHanging = await LightsBench.HealthOf(driver);

        // Let it go, and tick until a pass reads again: the released read may still be finishing at the first tick.
        held.Release();
        await LightsBench.EventuallyAsync(() =>
        {
            _bench.Tick();
            return driver.CheckHealthAsync(CancellationToken.None).Result[0].Condition == PartCondition.Ok;
        });

        Assert.That(whileHanging.Reason, Is.EqualTo(PartReason.NoResponse));
    }

    /// <summary>With the lights on, a read that fails asserts the inhibit.</summary>
    [Test]
    public async Task AReadThatFails_AssertsTheInhibit()
    {
        var driver = await LitAsync();
        _bench.Hardware.Fail(LightsCall.Read);

        _bench.Tick();

        await LightsBench.EventuallyAsync(() => _bench.Hardware.IsInhibited);
        await ThenLostAsync(driver);
    }

    /// <summary>With the lights on, a temperature no longer measured asserts the inhibit.</summary>
    [Test]
    public async Task ATemperatureNotMeasured_AssertsTheInhibit()
    {
        var driver = await LitAsync();
        _bench.Hardware.StopMeasuringTemperature();

        _bench.Tick();

        await LightsBench.EventuallyAsync(() => _bench.Hardware.IsInhibited);
        await ThenLostAsync(driver);
    }

    /// <summary>
    /// With the lights on and every pass stuck behind a held off, the watchdog asserts the inhibit at the first tick
    /// past the stale age, on its own timer.
    /// </summary>
    [Test]
    public async Task APassOlderThanTheStaleAge_AssertsTheInhibit()
    {
        var driver = await LitAsync();
        var held = _bench.Hardware.Hold(LightsCall.Switch);
        var off = driver.TurnOffAsync(CancellationToken.None);
        await held.Reached.WaitAsync(LightsBench.Wait);

        _bench.Tick(StalePeriods());

        var inhibited = _bench.Hardware.IsInhibited;
        held.Release();
        await off.WaitAsync(LightsBench.Wait);
        Assert.That(inhibited, Is.True);
    }

    /// <summary>
    /// With the lights on, a loop that throws ends, and the watchdog, seeing it ended, asserts the inhibit, so the
    /// lights go dark with nobody asking.
    /// </summary>
    [Test]
    public async Task ALoopThatThrows_WithTheLightsOn_AssertsTheInhibit()
    {
        var port = new BrokenPort(_bench.Hardware);
        await using var driver = await LitOverAsync(port);
        var lit = _bench.Hardware.IsLit;

        port.IsReadBroken = true;
        _bench.Tick(StalePeriods());
        await LightsBench.EventuallyAsync(() => _bench.Hardware.IsInhibited);

        Assert.Multiple(() =>
        {
            Assert.That(lit, Is.True);
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(_bench.Journal.Causes, Does.Contain(ProtectionCause.MonitoringLost));
        });
    }

    /// <summary>
    /// An inhibit that throws in the watchdog's timer is caught, noted once and asserted again at each tick, so the
    /// process lives on and the lights go dark as soon as the inhibit answers.
    /// </summary>
    [Test]
    public async Task AnInhibitThatThrowsInTheWatchdog_IsNotedOnce_AndTriedAgainUntilItHolds()
    {
        var port = new BrokenPort(_bench.Hardware);
        await using var driver = await LitOverAsync(port);

        port.IsReadBroken = true;
        port.IsInhibitBroken = true;
        _bench.Tick(StalePeriods() + 2);
        await LightsBench.EventuallyAsync(() => _bench.Journal.Causes.Contains(ProtectionCause.InhibitFailed));
        var litWhileFailing = _bench.Hardware.IsLit;

        port.IsInhibitBroken = false;
        _bench.Tick();
        await LightsBench.EventuallyAsync(() => _bench.Hardware.IsInhibited);

        Assert.Multiple(async () =>
        {
            Assert.That(litWhileFailing, Is.True);
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(_bench.Journal.Causes.Count(cause => cause == ProtectionCause.InhibitFailed), Is.EqualTo(1));
            Assert.That((await LightsBench.HealthOf(driver)).Condition, Is.EqualTo(PartCondition.Unavailable));
            Assert.That(async () => await driver.TurnOnAsync(CancellationToken.None),
                Throws.TypeOf<PartFailedException>());
        });
    }

    /// <summary>After lost monitoring with the lights on, a new driver is locked out, the marker still set.</summary>
    [Test]
    public async Task AfterLostMonitoringWhileOn_ANewDriverIsLockedOut()
    {
        await LoseMonitoringWhileOnAsync();

        var next = await QualifiedAgainAsync();

        Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
    }

    /// <summary>After lost monitoring with the lights on, an off proved by its read-back clears the marker.</summary>
    [Test]
    public async Task AfterLostMonitoringWhileOn_AProvedOffClearsTheMarker()
    {
        var driver = await LoseMonitoringWhileOnAsync();
        await driver.TurnOffAsync(CancellationToken.None);

        var next = await QualifiedAgainAsync();

        Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
    }

    /// <summary>
    /// With the lights off, lost monitoring refuses on until passes complete again, and saves nothing meanwhile.
    /// </summary>
    [Test]
    public async Task LostMonitoringWhileOff_RefusesOnUntilPassesComplete()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        var saved = await File.ReadAllBytesAsync(_bench.HistoryPath);
        _bench.Hardware.Fail(LightsCall.Read);
        _bench.Tick();
        await LightsBench.EventuallyAsync(() => driver.CheckHealthAsync(CancellationToken.None).Result[0] != Ok());

        Assert.That(async () => await driver.TurnOnAsync(CancellationToken.None), Throws.TypeOf<PartFailedException>());
        Assert.That(await File.ReadAllBytesAsync(_bench.HistoryPath), Is.EqualTo(saved));

        _bench.Tick();
        await LightsBench.EventuallyAsync(() => driver.CheckHealthAsync(CancellationToken.None).Result[0] == Ok());
        await driver.TurnOnAsync(CancellationToken.None);
        Assert.That(_bench.Hardware.IsLit, Is.True);
    }

    /// <summary>A port that never measures the temperature doesn't qualify.</summary>
    [Test]
    public async Task APortThatNeverMeasuresTheTemperature_DoesntQualify()
    {
        await _bench.InstallAsync();
        _bench.Hardware.StopMeasuringTemperature();
        var driver = _bench.NewDriver();

        Assert.Multiple(() =>
        {
            Assert.That(async () => await driver.QualifyAsync(CancellationToken.None),
                Throws.TypeOf<PartFailedException>());
            Assert.That(driver.IsQualified, Is.False);
        });
    }

    /// <summary>
    /// On, finding the last pass older than the stale age before the watchdog's next tick, refuses for itself, and
    /// nothing is lit.
    /// </summary>
    [Test]
    public async Task OnWithAStalePass_BeforeTheWatchdogTicks_IsRefused()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        _bench.Platform.HoldAt(FolderCall.Rename);
        var on = Task.Run(() => driver.TurnOnAsync(CancellationToken.None));
        Assert.That(_bench.Platform.WaitUntilHeld(LightsBench.Wait), Is.True);

        _bench.Tick(StalePeriods() - 1);
        _bench.Time.Advance(_bench.Hardware.Limits.SamplingPeriod / 2);
        _bench.Platform.Release();

        Assert.Multiple(() =>
        {
            Assert.That(async () => await on.WaitAsync(LightsBench.Wait), Throws.TypeOf<PartFailedException>());
            Assert.That(_bench.Journal.Causes, Has.No.Member(ProtectionCause.MonitoringLost));
            Assert.That(_bench.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>The watchdog firing after on's marker is saved, before its check, refuses on; nothing is lit.</summary>
    [Test]
    public async Task TheWatchdogFiringBeforeOnsCheck_RefusesOn()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        _bench.Platform.HoldAt(FolderCall.SyncFolder);
        var on = Task.Run(() => driver.TurnOnAsync(CancellationToken.None));
        Assert.That(_bench.Platform.WaitUntilHeld(LightsBench.Wait), Is.True);

        _bench.Tick(StalePeriods());
        _bench.Platform.Release();

        Assert.Multiple(() =>
        {
            Assert.That(async () => await on.WaitAsync(LightsBench.Wait), Throws.TypeOf<PartFailedException>());
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.MonitoringLost));
            Assert.That(_bench.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// The watchdog firing after on's check, with the switch held, leaves the output dark once it is released.
    /// </summary>
    [Test]
    public async Task TheWatchdogFiringDuringOnsSwitch_LeavesTheOutputDark()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        var held = _bench.Hardware.Hold(LightsCall.Switch);
        var on = driver.TurnOnAsync(CancellationToken.None);
        await held.Reached.WaitAsync(LightsBench.Wait);

        _bench.Tick(StalePeriods());
        held.Release();
        await on.WaitAsync(LightsBench.Wait);

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That((await LightsBench.HealthOf(driver)).Condition, Is.EqualTo(PartCondition.Unavailable));
        });
    }

    /// <summary>A qualified driver with the lights switched on.</summary>
    private async Task<InfraredLightsDriver> LitAsync()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        Assert.That(_bench.Hardware.IsLit, Is.True);
        return driver;
    }

    /// <summary>A driver over this port, its history installed, qualified and switched on.</summary>
    private async Task<InfraredLightsDriver> LitOverAsync(BrokenPort port)
    {
        await _bench.InstallAsync();
        var location = new HistoryLocation(_bench.Folder, _bench.Platform.CreateWriter);
        var driver = new InfraredLightsDriver(port, location, _bench.Journal, _bench.Time);
        await driver.QualifyAsync(CancellationToken.None);
        await driver.TurnOnAsync(CancellationToken.None);
        return driver;
    }

    /// <summary>Lit lights whose next read fails, once the watchdog's inhibit is in.</summary>
    private async Task<InfraredLightsDriver> LoseMonitoringWhileOnAsync()
    {
        var driver = await LitAsync();
        _bench.Hardware.Fail(LightsCall.Read);
        _bench.Tick();
        await LightsBench.EventuallyAsync(() => _bench.Hardware.IsInhibited);
        return driver;
    }

    /// <summary>The lights are dark, unavailable for no response, and monitoring lost is noted.</summary>
    private async Task ThenLostAsync(InfraredLightsDriver driver)
    {
        await LightsBench.EventuallyAsync(() => _bench.Journal.Causes.Contains(ProtectionCause.MonitoringLost));
        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(
                new PartHealth(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.NoResponse)));
        });
    }

    /// <summary>A new driver over the same folder, qualified, as the program would be after a restart.</summary>
    private async Task<InfraredLightsDriver> QualifiedAgainAsync()
    {
        var driver = _bench.NewDriver();
        await driver.QualifyAsync(CancellationToken.None);
        return driver;
    }

    /// <summary>How many sampling periods first pass the stale age.</summary>
    private int StalePeriods() =>
        (int)(_bench.Hardware.Limits.StaleAge / _bench.Hardware.Limits.SamplingPeriod) + 1;

    /// <summary>The lights' health when ok.</summary>
    private static PartHealth Ok() => PartHealth.Ok(DevicePart.InfraredLights);

    /// <summary>The lights' health while locked out.</summary>
    private static PartHealth Locked() =>
        new(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.ProtectionLockout);
}
