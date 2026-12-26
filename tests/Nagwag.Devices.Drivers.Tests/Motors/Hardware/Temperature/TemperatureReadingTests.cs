using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;

namespace Nagwag.Devices.Drivers.Tests.Motors.Hardware.Temperature;

/// <summary>A probe's reading is a true number or a fault, so no limit can be passed by something in between.</summary>
public sealed class TemperatureReadingTests
{
    /// <summary>A reading holds a temperature or a fault, and never both.</summary>
    [Test]
    public void AReading_IsATemperatureOrAFault()
    {
        var measured = new TemperatureReading(44.9375);
        var unread = new TemperatureReading(TemperatureFault.CheckFailed);

        Assert.That((measured.Celsius, measured.Fault), Is.EqualTo(((double?)44.9375, (TemperatureFault?)null)));
        Assert.That((unread.Celsius, unread.Fault),
            Is.EqualTo(((double?)null, (TemperatureFault?)TemperatureFault.CheckFailed)));
    }

    /// <summary>A number that isn't finite is no temperature.</summary>
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void ANumberThatIsNotFinite_IsRefused(double celsius) =>
        Assert.That(() => new TemperatureReading(celsius), Throws.InstanceOf<ArgumentOutOfRangeException>());
}
