using Nagwag.Devices.Contract.Presence;

namespace Nagwag.Devices.Contract.Tests.Presence;

/// <summary>The radar measures how far away something is, so a distance is never below nothing.</summary>
public class RadarReadingTests
{
    /// <summary>Nothing at all, right at the sensor, and something a few metres off are all readings.</summary>
    [TestCase(false, 0.0)]
    [TestCase(true, 0.0)]
    [TestCase(true, 4.2)]
    public void ADistanceOfNothingOrMore_IsKept(bool detected, double metres) =>
        Assert.That(new RadarReading(detected, metres).Metres, Is.EqualTo(metres));

    /// <summary>A negative distance is refused, and says the distance is what's wrong.</summary>
    [Test]
    public void ANegativeDistance_IsRefused()
    {
        var refusal = Assert.Throws<ArgumentOutOfRangeException>(() => _ = new RadarReading(true, -0.5));

        Assert.That(refusal.ParamName, Is.EqualTo(nameof(RadarReading.Metres)));
    }

    /// <summary>A distance that isn't a number, or is endless either way, is refused, naming the distance.</summary>
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void ADistanceThatIsntFinite_IsRefused(double metres)
    {
        var refusal = Assert.Throws<ArgumentOutOfRangeException>(() => _ = new RadarReading(true, metres));

        Assert.That(refusal.ParamName, Is.EqualTo(nameof(RadarReading.Metres)));
    }
}
