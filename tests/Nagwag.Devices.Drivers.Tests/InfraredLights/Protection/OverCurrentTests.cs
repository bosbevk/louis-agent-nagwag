using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.History.Trips;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Storage.Testing;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Protection;

/// <summary>
/// Over-current, caught by the safety loop: the lights switched off, the trip saved before anything can clear it, one
/// trip cleared at the next qualification and still counted, and too many in the window a lockout.
/// </summary>
public sealed class OverCurrentTests
{
    private const double TooMuch = 2.0;
    private const double Normal = 0.5;

    private LightsBench _bench = null!;

    /// <summary>A fresh bench for each test.</summary>
    [SetUp]
    public void MakeTheBench() => _bench = new LightsBench();

    /// <summary>Takes the bench away again.</summary>
    [TearDown]
    public void RemoveTheBench() => _bench.Dispose();

    /// <summary>
    /// An over-current trips on the loop alone, with no health check asked for: the lights go dark and show
    /// over-current.
    /// </summary>
    [Test]
    public async Task AnOverCurrent_TripsOnTheLoop()
    {
        var driver = await LitAsync(await _bench.InstalledAndQualifiedAsync());

        await TripAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(
                new PartHealth(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.OverCurrent)));
            Assert.That(async () => await driver.TurnOnAsync(CancellationToken.None),
                Throws.TypeOf<PartFailedException>());
        });
    }

    /// <summary>A trip lies on the disk under its kind's wire name, never the name the code gives it.</summary>
    [Test]
    public async Task ASavedTrip_IsWrittenByItsWireName()
    {
        await LitAsync(await _bench.InstalledAndQualifiedAsync());

        await TripAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_bench.HistoryText(), Does.Contain("over_current"));
            Assert.That(_bench.HistoryText(), Does.Not.Contain(nameof(TripKind.OverCurrent)));
        });
    }

    /// <summary>One over-current clears at the next qualification, and the lights may go on again.</summary>
    [Test]
    public async Task OneOverCurrent_ClearsAtTheNextQualification()
    {
        await LitAsync(await _bench.InstalledAndQualifiedAsync());
        await TripAsync();

        var next = await QualifiedAgainAsync();
        await next.TurnOnAsync(CancellationToken.None);

        Assert.Multiple(async () =>
        {
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
            Assert.That(_bench.Hardware.IsLit, Is.True);
        });
    }

    /// <summary>
    /// Each trip stays counted across a restart, so the window's last trip is a lockout, and a restart doesn't clear
    /// it.
    /// </summary>
    [Test]
    public async Task RepeatedOverCurrent_IsALockout_ThatARestartKeeps()
    {
        // Each restart stops the driver before it, as the program does: one driver watches the hardware at a time.
        var driver = await _bench.InstalledAndQualifiedAsync();
        for (var trip = 1; trip <= _bench.Hardware.Limits.TripsToLockout; trip++)
        {
            if (trip > 1)
                driver = await _bench.RestartAsync(driver);
            await LitAsync(driver);
            await TripAsync(trip);
        }

        var next = await QualifiedAgainAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.RepeatedOverCurrent));
        });
    }

    /// <summary>A trip whose save fails is a lockout at once, and a new driver still is.</summary>
    [Test]
    public async Task AFailedTripSave_IsALockout_AndANewDriverStillIs()
    {
        var driver = await LitAsync(await _bench.InstalledAndQualifiedAsync());
        _bench.Platform.FailAt(FolderCall.Rename);

        await TripAsync();
        var next = await QualifiedAgainAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
            Assert.That(_bench.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// A trip whose save fails at its folder sync is a lockout at once, and a new driver is too, whichever file it
    /// finds: the trip's, or the one before it that a power cut brings back.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ATripSaveFailingAtItsFolderSync_IsALockout_WhicheverFileIsFound(bool powerCut)
    {
        var driver = await LitAsync(await _bench.InstalledAndQualifiedAsync());
        _bench.Platform.FailAt(FolderCall.SyncFolder);

        await TripAsync();
        if (powerCut)
            _bench.Platform.CutPower();
        var next = await QualifiedAgainAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
        });
    }

    /// <summary>A trip that can't prove off asserts the inhibit, and keeps the marker for next time.</summary>
    [Test]
    public async Task ATripThatCantProveOff_AssertsTheInhibit_AndKeepsTheMarker()
    {
        await LitAsync(await _bench.InstalledAndQualifiedAsync());
        _bench.Hardware.Fail(LightsCall.ReadOutput);

        await TripAsync();
        var next = await QualifiedAgainAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
        });
    }

    /// <summary>The lights switched on through this driver, drawing a normal current.</summary>
    private async Task<InfraredLightsDriver> LitAsync(InfraredLightsDriver driver)
    {
        _bench.Hardware.Draw(Normal);
        await driver.TurnOnAsync(CancellationToken.None);
        Assert.That(_bench.Hardware.IsLit, Is.True);
        return driver;
    }

    /// <summary>Draws too much current until the loop's next pass has tripped, the trip's note being the nth.</summary>
    private async Task TripAsync(int nth = 1)
    {
        _bench.Hardware.Draw(TooMuch);
        _bench.Tick();
        await LightsBench.EventuallyAsync(() =>
            _bench.Journal.Causes.Count(cause => cause == ProtectionCause.OverCurrentTrip) == nth);
        _bench.Hardware.Draw(Normal);
    }

    /// <summary>A new driver over the same folder, qualified, as the program would be after a restart.</summary>
    private async Task<InfraredLightsDriver> QualifiedAgainAsync()
    {
        var driver = _bench.NewDriver();
        await driver.QualifyAsync(CancellationToken.None);
        return driver;
    }

    /// <summary>The lights' health while locked out.</summary>
    private static PartHealth Locked() =>
        new(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.ProtectionLockout);
}
