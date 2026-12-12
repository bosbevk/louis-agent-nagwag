using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights;

/// <summary>
/// The lights' orderly stop: their loop ended, the output proved dark, and the clean off saved, so the next start finds
/// no marker; a driver that never qualified, or whose turn isn't free in time, saves nothing and keeps the marker as
/// it found it.
/// </summary>
public sealed class StopTests
{
    private LightsBench _bench = null!;

    /// <summary>A fresh bench for each test.</summary>
    [SetUp]
    public void MakeTheBench() => _bench = new LightsBench();

    /// <summary>Takes the bench away again.</summary>
    [TearDown]
    public void RemoveTheBench() => _bench.Dispose();

    /// <summary>
    /// Letting the driver go waits for a pass stuck in a switch that may take longer, and doesn't answer, only a
    /// read's deadline on the device's clock, then walks away, so the program can always end; the pass, when its
    /// switch answers at last, only finishes its trip, leaving the lights dark and the trip saved.
    /// </summary>
    [Test]
    public async Task LettingGo_WalksAwayFromAPassStuckInASwitch()
    {
        await _bench.InstallAsync();
        var port = new BrokenPort(_bench.Hardware) { Limits = LightsBench.LimitsWithSlowSwitch() };
        var driver = _bench.NewDriver(port);
        await driver.QualifyAsync(CancellationToken.None);
        await driver.TurnOnAsync(CancellationToken.None);
        var held = _bench.Hardware.Hold(Emulators.Lights.LightsCall.Switch);
        _bench.Hardware.Draw(2.0);
        _bench.Tick();
        await held.Reached.WaitAsync(LightsBench.Wait);

        var lettingGo = driver.DisposeAsync().AsTask();
        await LightsBench.EventuallyAsync(() =>
        {
            _bench.Time.Advance(TimeSpan.FromMilliseconds(500));
            return lettingGo.IsCompleted;
        });
        var walkedAway = lettingGo.IsCompletedSuccessfully;

        // The pass walked away from carries on once its switch answers; its notes come only after its save is done.
        held.Release();
        await LightsBench.EventuallyAsync(() => _bench.Journal.Causes.Contains(ProtectionCause.OverCurrentTrip));

        Assert.Multiple(() =>
        {
            Assert.That(walkedAway, Is.True);
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(_bench.SavedHistory().Trips, Is.Not.Empty);
        });
    }

    /// <summary>A stop after on leaves the lights dark, the marker cleared, and the next start ok.</summary>
    [Test]
    public async Task AStopAfterOn_LeavesTheLightsDark_AndTheNextStartOk()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);

        await driver.StopAsync(CancellationToken.None);
        var next = await _bench.RestartAsync(driver);

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(_bench.SavedHistory().MayBeOn, Is.False);
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
        });
    }

    /// <summary>Once stopped, the lights refuse on, and nothing lights.</summary>
    [Test]
    public async Task OnceStopped_OnIsRefused()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.StopAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(() => driver.TurnOnAsync(CancellationToken.None), Throws.InstanceOf<PartFailedException>());
            Assert.That(_bench.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// After on and a clean stop, an off is still answered: it succeeds, saves nothing, since the stop already cleared
    /// the marker, and nothing lights.
    /// </summary>
    [Test]
    public async Task AnOffAfterACleanStop_IsAnswered_AndSavesNothing()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        await driver.StopAsync(CancellationToken.None);
        var stopped = _bench.FolderBytes();

        await driver.TurnOffAsync(CancellationToken.None).WaitAsync(LightsBench.Wait);

        Assert.Multiple(() =>
        {
            Assert.That(_bench.FolderBytes(), Is.EqualTo(stopped));
            Assert.That(_bench.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// After a stop whose own read-back failed, keeping the marker, an off with the read-back working again proves
    /// the output dark and clears the marker, so the next start is ok, no interrupted session.
    /// </summary>
    [Test]
    public async Task AnOffAfterAStopThatCouldntProveDark_ClearsTheMarker()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        _bench.Hardware.Fail(Emulators.Lights.LightsCall.ReadOutput);
        Assert.That(async () => await driver.StopAsync(CancellationToken.None), Throws.TypeOf<PartFailedException>());
        var markedAfterTheStop = _bench.SavedHistory().MayBeOn;

        await driver.TurnOffAsync(CancellationToken.None).WaitAsync(LightsBench.Wait);
        var next = await _bench.RestartAsync(driver);

        Assert.Multiple(async () =>
        {
            Assert.That(markedAfterTheStop, Is.True);
            Assert.That(_bench.SavedHistory().MayBeOn, Is.False);
            Assert.That(_bench.Journal.Causes, Has.No.Member(ProtectionCause.InterruptedSession));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
        });
    }

    /// <summary>
    /// After a stop, an off whose caller has already given up is cancelled before it switches or reads anything.
    /// </summary>
    [Test]
    public async Task AnOffAfterTheStop_AlreadyGivenUp_TouchesNothing()
    {
        await _bench.InstallAsync();
        var port = new BrokenPort(_bench.Hardware);
        var driver = _bench.NewDriver(port);
        await driver.QualifyAsync(CancellationToken.None);
        await driver.StopAsync(CancellationToken.None);
        var switches = port.SwitchCalls;
        var reads = port.ReadOutputCalls;
        using var givenUp = new CancellationTokenSource();
        await givenUp.CancelAsync();
        var token = givenUp.Token;

        var turningOff = () => driver.TurnOffAsync(token);

        Assert.That(turningOff, Throws.InstanceOf<OperationCanceledException>());
        Assert.Multiple(() =>
        {
            Assert.That(port.SwitchCalls, Is.EqualTo(switches));
            Assert.That(port.ReadOutputCalls, Is.EqualTo(reads));
        });
    }

    /// <summary>
    /// A bare inhibit on a healthy driver shows the lights locked out at once, since only a restart clears it, beside
    /// the ok they showed before it.
    /// </summary>
    [Test]
    public async Task ABareInhibit_ShowsALockout()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        var before = await LightsBench.HealthOf(driver);

        driver.AssertInhibit();

        Assert.Multiple(async () =>
        {
            Assert.That(before, Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
        });
    }

    /// <summary>An inhibit the hardware throws on still shows the lights as a fault of the hardware.</summary>
    [Test]
    public async Task AnInhibitTheHardwareThrowsOn_StillShowsAHardwareFault()
    {
        await _bench.InstallAsync();
        var port = new BrokenPort(_bench.Hardware) { IsInhibitBroken = true };
        var driver = _bench.NewDriver(port);
        await driver.QualifyAsync(CancellationToken.None);

        Assert.That(driver.AssertInhibit, Throws.InstanceOf<IOException>());

        Assert.That((await LightsBench.HealthOf(driver)).Reason, Is.EqualTo(PartReason.HardwareFault));
    }

    /// <summary>
    /// A bare stop of a healthy driver, with no inhibit asserted, shows the lights locked out, since only a restart
    /// clears it.
    /// </summary>
    [Test]
    public async Task ABareStop_ShowsALockout()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();

        await driver.StopAsync(CancellationToken.None);

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsInhibited, Is.False);
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
        });
    }

    /// <summary>A driver that never qualified saves nothing at its stop.</summary>
    [Test]
    public async Task ADriverThatNeverQualified_SavesNothing()
    {
        await _bench.InstallAsync();
        var before = _bench.FolderBytes();
        await using var driver = _bench.NewDriver();

        await driver.StopAsync(CancellationToken.None);

        Assert.That(_bench.FolderBytes(), Is.EqualTo(before));
    }

    /// <summary>A stop whose turn isn't free in time saves nothing, and the marker stays as it was found.</summary>
    [Test]
    public async Task AStopWhoseTurnIsntFree_KeepsTheMarker()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        await _bench.PassAsync();
        using var bound = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        var stopping = driver.StopAsync(bound.Token);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await stopping, Throws.InstanceOf<OperationCanceledException>());
            Assert.That(_bench.SavedHistory().MayBeOn, Is.True);
        });
        _bench.Settle();
    }

    /// <summary>The lights' health while locked out.</summary>
    private static PartHealth Locked() =>
        new(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.ProtectionLockout);
}
