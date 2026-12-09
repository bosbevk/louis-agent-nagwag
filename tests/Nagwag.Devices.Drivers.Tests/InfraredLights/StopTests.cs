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
    /// Letting the driver go waits for a pass stuck in a switch that never answers only a read's deadline on the
    /// device's clock, then walks away, so the program can always end; the pass, when its switch answers at last,
    /// only finishes its trip, leaving the lights dark and the trip saved.
    /// </summary>
    [Test]
    public async Task LettingGo_WalksAwayFromAPassStuckInASwitch()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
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
}
