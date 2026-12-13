using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Storage.Testing;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Protection;

/// <summary>
/// The exposure record: the hottest reading above the LED's rating, how often and for how long, saved for whoever
/// looks after the lights, and never a trip or a lockout.
/// </summary>
public sealed class ExposureTests
{
    private const double Room = 25;

    private LightsBench _bench = null!;
    private InfraredLightsDriver _driver = null!;

    /// <summary>A fresh bench and an installed, qualified driver for each test.</summary>
    [SetUp]
    public async Task MakeTheBench()
    {
        _bench = new LightsBench();
        _driver = await _bench.InstalledAndQualifiedAsync();
    }

    /// <summary>Takes the bench away again.</summary>
    [TearDown]
    public void RemoveTheBench() => _bench.Dispose();

    /// <summary>
    /// Readings over the rating save the peak, the count and the running time above it, and count toward no lockout.
    /// </summary>
    [Test]
    public async Task ReadingsOverTheRating_SaveThePeakTheCountAndTheTime()
    {
        await ExposeAsync(90, 95, 92);

        var exposure = _bench.SavedHistory().Exposure;

        Assert.Multiple(() =>
        {
            Assert.That(exposure.Count, Is.EqualTo(1));
            Assert.That(exposure.PeakCelsius, Is.EqualTo(95));
            Assert.That(exposure.TimeAbove, Is.EqualTo(_bench.Hardware.Limits.SamplingPeriod * 2));
            Assert.That(_bench.SavedHistory().Trips, Is.Empty);
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.Exposure));
        });
    }

    /// <summary>Once the board has cooled and held, the lights are ok with no reason, and the record stays.</summary>
    [Test]
    public async Task AfterTheHoldClears_TheLightsAreOk_AndTheRecordStays()
    {
        await ExposeAsync(90);

        await _bench.PassAsync(HoldPasses());

        Assert.Multiple(async () =>
        {
            Assert.That(await LightsBench.HealthOf(_driver), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
            Assert.That(_bench.SavedHistory().Exposure.Count, Is.EqualTo(1));
        });
    }

    /// <summary>The record survives a new driver, which goes on counting from it; the peak only ever rises.</summary>
    [Test]
    public async Task TheRecord_SurvivesANewDriver_AndItsPeakOnlyRises()
    {
        await ExposeAsync(95);
        _driver = await _bench.RestartAsync(_driver);

        await ExposeAsync(88);

        var exposure = _bench.SavedHistory().Exposure;
        Assert.Multiple(() =>
        {
            Assert.That(exposure.Count, Is.EqualTo(2));
            Assert.That(exposure.PeakCelsius, Is.EqualTo(95));
        });
    }

    /// <summary>
    /// A save of the record that keeps failing keeps the lights held, after the board has cooled, until one holds; on
    /// lights nothing before it is kept, and it is never a lockout.
    /// </summary>
    [Test]
    public async Task AFailedSave_KeepsTheHold_UntilASaveHolds()
    {
        _bench.Platform.FailAt(FolderCall.Rename);
        _bench.Hardware.Warm(90);
        await _bench.PassAsync();
        _bench.Hardware.Warm(Room);
        for (var pass = 0; pass < HoldPasses(); pass++)
        {
            _bench.Platform.FailAt(FolderCall.Rename);
            await _bench.PassAsync();
        }

        var held = await LightsBench.HealthOf(_driver);
        // The held pass tries the owed save once more as it finishes, before on can take the turn: it fails too.
        _bench.Platform.FailAt(FolderCall.Rename);
        _bench.Settle();
        var refused = Assert.ThrowsAsync<PartFailedException>(() => _driver.TurnOnAsync(CancellationToken.None));
        await _bench.PassAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(held, Is.EqualTo(
                new PartHealth(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.Overheated)));
            Assert.That(refused, Is.Not.Null);
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(await LightsBench.HealthOf(_driver), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
            Assert.That(_bench.SavedHistory().Exposure.Count, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// With an exposure record still owed after the heat has cleared, a current unmeasured shows above it, as bad
    /// readings.
    /// </summary>
    [Test]
    public async Task TheCurrentUnmeasured_ShowsAboveAnOwedRecord()
    {
        _bench.Hardware.StopMeasuringCurrent();
        _bench.Platform.FailAt(FolderCall.Rename);
        _bench.Hardware.Warm(90);
        await _bench.PassAsync();
        _bench.Hardware.Warm(Room);
        for (var pass = 0; pass < HoldPasses(); pass++)
        {
            _bench.Platform.FailAt(FolderCall.Rename);
            await _bench.PassAsync();
        }

        var held = await LightsBench.HealthOf(_driver);
        _bench.Platform.FailAt(FolderCall.Rename);
        _bench.Settle();

        Assert.Multiple(() =>
        {
            Assert.That(held, Is.EqualTo(
                new PartHealth(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.BadReadings)));
            Assert.That(_bench.SavedHistory().Exposure.Count, Is.Zero);
        });
    }

    /// <summary>A reading exactly at the rating records nothing.</summary>
    [Test]
    public async Task AReadingAtTheRating_RecordsNothing()
    {
        await ExposeAsync(_bench.Hardware.Limits.LedRatingCelsius);

        Assert.That(_bench.SavedHistory().Exposure.Count, Is.Zero);
    }

    /// <summary>The reading qualification takes is recorded like any other.</summary>
    [Test]
    public async Task TheReadingAtQualification_IsRecorded()
    {
        _bench.Hardware.Warm(90);

        await _bench.RestartAsync(_driver);

        Assert.Multiple(() =>
        {
            Assert.That(_bench.SavedHistory().Exposure.Count, Is.EqualTo(1));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.Exposure));
        });
    }

    /// <summary>One pass at each of these temperatures, then one at room temperature to end the exposure.</summary>
    private async Task ExposeAsync(params double[] celsius)
    {
        foreach (var reading in celsius)
        {
            _bench.Hardware.Warm(reading);
            await _bench.PassAsync();
        }

        _bench.Hardware.Warm(Room);
        await _bench.PassAsync();
    }

    /// <summary>How many passes a cool board takes to clear: the hold, and the pass that starts it.</summary>
    private int HoldPasses() =>
        (int)(_bench.Hardware.Limits.ClearingHold / _bench.Hardware.Limits.SamplingPeriod) + 1;
}
