using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;

namespace Nagwag.Devices.Contract.Tests.Presence;

/// <summary>
/// A presence sensor answers for two parts, the radar and the heat sensor, said once on the contract that the
/// service, the pretend sensor and a real driver all share.
/// </summary>
public class PresenceSensorPartsTests
{
    /// <summary>The parts are the radar and the heat sensor, in that order.</summary>
    [Test]
    public void APresenceSensor_AnswersForTheRadarAndTheHeatSensor() =>
        Assert.That(IPresenceSensor.Parts, Is.EqualTo(new[] { DevicePart.Radar, DevicePart.HeatSensor }));

    /// <summary>No one who reads the parts can change them for everyone else.</summary>
    [Test]
    public void TheParts_CannotBeChangedByWhoeverReadsThem() =>
        Assert.That(IPresenceSensor.Parts, Is.Not.InstanceOf<DevicePart[]>().And.Not.InstanceOf<List<DevicePart>>());
}
