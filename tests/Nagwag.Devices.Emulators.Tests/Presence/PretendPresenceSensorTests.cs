using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Emulators.Tests.Presence;

/// <summary>
/// The pretend presence sensor senses nothing until a test says what it senses, then answers just that, and answers
/// each part's health as a test set it. What every presence sensor keeps is in the shared contract's tests.
/// </summary>
public class PretendPresenceSensorTests
{
    /// <summary>A sensor no test has set: the radar sees nothing, at 0 metres, and nothing is warm.</summary>
    [Test]
    public async Task AtFirst_NothingIsSensed()
    {
        var reading = await new PretendPresenceSensor().ReadAsync(CancellationToken.None);

        Assert.That(reading, Is.EqualTo(new PresenceReading(new RadarReading(false, 0), new HeatReading(false))));
    }

    /// <summary>A reading a test set is the reading read, with the one movement it made of the heat sensor.</summary>
    [Test]
    public async Task AReadingSensed_IsTheReadingRead()
    {
        var sensor = new PretendPresenceSensor();
        var someone = new PresenceReading(new RadarReading(true, 3.5), new HeatReading(true));

        sensor.Sense(someone);
        var reading = await sensor.ReadAsync(CancellationToken.None);

        Assert.That(reading, Is.EqualTo(someone with { HeatMovements = 1 }));
    }

    /// <summary>A reading further than the radar's reach is still kept as data, never refused.</summary>
    [Test]
    public async Task AReadingPastTheReach_IsStillRead()
    {
        var sensor = new PretendPresenceSensor();
        var far = new PresenceReading(new RadarReading(true, 6.25), new HeatReading(false));

        sensor.Sense(far);
        var reading = await sensor.ReadAsync(CancellationToken.None);

        Assert.That(reading, Is.EqualTo(far));
    }

    /// <summary>
    /// A radar that sees no one can't give a distance, so a reading that says both is refused, naming the reading as
    /// what's wrong.
    /// </summary>
    [Test]
    public void ARadarThatSeesNoOneButGivesADistance_IsRefused()
    {
        var impossible = new PresenceReading(new RadarReading(false, 3.0), new HeatReading(false));

        var refusal = Assert.Throws<ArgumentException>(() => new PretendPresenceSensor().Sense(impossible));

        Assert.That(refusal.ParamName, Is.EqualTo("reading"));
    }

    /// <summary>
    /// The readings a radar can give are all taken: someone at a distance, at 0 or at no distance measured, and no
    /// one at 0.
    /// </summary>
    [TestCase(true, 3.0)]
    [TestCase(true, 0.0)]
    [TestCase(true, null)]
    [TestCase(false, 0.0)]
    public async Task AReadingTheRadarCanGive_IsTaken(bool detected, double? metres)
    {
        var sensor = new PretendPresenceSensor();
        var possible = new PresenceReading(new RadarReading(detected, metres), new HeatReading(false));

        sensor.Sense(possible);
        var reading = await sensor.ReadAsync(CancellationToken.None);

        Assert.That(reading, Is.EqualTo(possible));
    }

    /// <summary>A new sensor answers for the radar and the heat sensor apart, both ok.</summary>
    [Test]
    public async Task ANewSensor_AnswersTheRadarAndTheHeatSensorApart()
    {
        var health = await new PretendPresenceSensor().CheckHealthAsync(CancellationToken.None);

        Assert.That(health,
            Is.EqualTo(new[] { PartHealth.Ok(DevicePart.Radar), PartHealth.Ok(DevicePart.HeatSensor) }));
    }

    /// <summary>The radar can fail while the heat sensor holds, each answered as it is.</summary>
    [Test]
    public async Task TheRadarFailed_LeavesTheHeatSensorOk()
    {
        var sensor = new PretendPresenceSensor();
        var silent = new PartHealth(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse);

        sensor.Answer(silent);
        var health = await sensor.CheckHealthAsync(CancellationToken.None);

        Assert.That(health, Is.EqualTo(new[] { silent, PartHealth.Ok(DevicePart.HeatSensor) }));
    }

    /// <summary>A part the sensor doesn't hold is refused, naming the health as what's wrong.</summary>
    [Test]
    public void APartItDoesntHold_IsRefused()
    {
        var speaker = new PartHealth(DevicePart.Speaker, PartCondition.Unavailable, PartReason.HardwareFault);

        var refusal = Assert.Throws<ArgumentException>(() => new PretendPresenceSensor().Answer(speaker));

        Assert.That(refusal.ParamName, Is.EqualTo("health"));
    }
}
