using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;

namespace Nagwag.Devices.Contract.Tests.Health.Reporting;

/// <summary>
/// A way of watching that fails travels by a code of its own, with the parts it can't see, and nothing but the
/// contract's own codes can travel in it.
/// </summary>
public class MonitoringFaultTests
{
    /// <summary>The two kinds are every way of watching, each by its name, so a third must be named here too.</summary>
    [Test]
    public void TheKinds_AreTheTwo_EachByItsName() =>
        Assert.That(Enum.GetValues<MonitoringKind>().Select(kind => kind.Wire()),
            Is.EqualTo((string[])["presence_sampling_failed", "health_check_failed"]));

    /// <summary>A fault keeps the way of watching and the parts it can't see, as given.</summary>
    [Test]
    public void AFault_KeepsItsKindAndItsParts()
    {
        var fault = new MonitoringFault(MonitoringKind.PresenceSampling, [DevicePart.Radar, DevicePart.HeatSensor]);

        Assert.Multiple(() =>
        {
            Assert.That(fault.Monitor, Is.EqualTo(MonitoringKind.PresenceSampling));
            Assert.That(fault.Parts, Is.EqualTo((DevicePart[])[DevicePart.Radar, DevicePart.HeatSensor]));
        });
    }

    /// <summary>A number that isn't one of the kinds is refused, naming the monitor.</summary>
    [Test]
    public void AKindThatIsntOne_IsRefused()
    {
        var refusal = Assert.Throws<ArgumentException>(() =>
            _ = new MonitoringFault((MonitoringKind)99, [DevicePart.Radar]));

        Assert.That(refusal.ParamName, Is.EqualTo("monitor"));
    }

    /// <summary>A number that isn't one of the parts is refused, naming the parts.</summary>
    [Test]
    public void APartThatIsntOne_IsRefused()
    {
        var refusal = Assert.Throws<ArgumentException>(() =>
            _ = new MonitoringFault(MonitoringKind.HealthCheck, [DevicePart.Radar, (DevicePart)99]));

        Assert.That(refusal.ParamName, Is.EqualTo("parts"));
    }
}
