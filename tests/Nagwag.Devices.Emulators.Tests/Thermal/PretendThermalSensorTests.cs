using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Thermal;
using Nagwag.Devices.Emulators.Thermal;

namespace Nagwag.Devices.Emulators.Tests.Thermal;

/// <summary>
/// The pretend thermal sensor finds no warm places until a test says which, then answers those, in order, as they
/// were when the test said so.
/// </summary>
public class PretendThermalSensorTests
{
    /// <summary>A person by the gate and a cat on the wall, in that order.</summary>
    private static readonly Hotspot Person = new(10, 8, 4, 9, 34.5);

    private static readonly Hotspot Cat = new(25, 2, 2, 1, 31.0);

    /// <summary>A sensor no test has set finds nothing warm.</summary>
    [Test]
    public async Task AtFirst_NoHotspots() =>
        Assert.That(await new PretendThermalSensor().FindHotspotsAsync(CancellationToken.None), Is.Empty);

    /// <summary>The hotspots a test set are the ones found, in the same order.</summary>
    [Test]
    public async Task HotspotsSensed_AreTheHotspotsFound_InOrder()
    {
        var sensor = new PretendThermalSensor();

        sensor.Sense([Person, Cat]);
        var found = await sensor.FindHotspotsAsync(CancellationToken.None);

        Assert.That(found, Is.EqualTo(new[] { Person, Cat }));
    }

    /// <summary>A test that changes its list afterwards doesn't change what the sensor answers.</summary>
    [Test]
    public async Task ChangingTheListAfterwards_ChangesNothingTheSensorAnswers()
    {
        var sensor = new PretendThermalSensor();
        List<Hotspot> hotspots = [Person];

        sensor.Sense(hotspots);
        hotspots.Add(Cat);
        var found = await sensor.FindHotspotsAsync(CancellationToken.None);

        Assert.That(found, Is.EqualTo(new[] { Person }));
    }

    /// <summary>A search whose caller has already given up answers nothing.</summary>
    [Test]
    public void ASearchAlreadyCancelled_Throws() =>
        Assert.That(
            async () => await new PretendThermalSensor().FindHotspotsAsync(new CancellationToken(canceled: true)),
            Throws.InstanceOf<OperationCanceledException>());

    /// <summary>
    /// With the sensor not ok, a search fails as a real driver's would, naming the sensor and why, and finds nothing.
    /// </summary>
    [Test]
    public void WithTheSensorFailed_ASearchFailsNamingIt()
    {
        var sensor = new PretendThermalSensor();
        sensor.Sense([Person]);
        sensor.Answer(new PartHealth(DevicePart.ThermalSensor, PartCondition.Degraded, "half its grid reads zero"));

        var failure = Assert.ThrowsAsync<PartFailedException>(() => sensor.FindHotspotsAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Part, Is.EqualTo(DevicePart.ThermalSensor));
            Assert.That(failure?.Reason, Is.EqualTo("half its grid reads zero"));
        });
    }

    /// <summary>A new sensor answers for itself, ok, and then the failure a test sets.</summary>
    [Test]
    public async Task TheSensor_AnswersOk_ThenTheFailureSet()
    {
        var sensor = new PretendThermalSensor();
        var dim = new PartHealth(DevicePart.ThermalSensor, PartCondition.Degraded, "half its grid reads zero");

        var before = await sensor.CheckHealthAsync(CancellationToken.None);
        sensor.Answer(dim);
        var after = await sensor.CheckHealthAsync(CancellationToken.None);

        Assert.That(before, Is.EqualTo(new[] { PartHealth.Ok(DevicePart.ThermalSensor) }));
        Assert.That(after, Is.EqualTo(new[] { dim }));
    }
}
