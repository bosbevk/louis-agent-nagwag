using System.Text.Json;
using Nagwag.Devices.Contract.Presence;

namespace Nagwag.Devices.Contract.Tests.Presence;

/// <summary>
/// The radar measures how far away something is, so a distance is never below nothing, and only someone it senses
/// without a measurement has no distance at all.
/// </summary>
public class RadarReadingTests
{
    /// <summary>Nothing at all, right at the sensor, and something a few metres off are all readings.</summary>
    [TestCase(false, 0.0)]
    [TestCase(true, 0.0)]
    [TestCase(true, 4.2)]
    public void ADistanceOfNothingOrMore_IsKept(bool detected, double metres) =>
        Assert.That(new RadarReading(detected, metres).Metres, Is.EqualTo(metres));

    /// <summary>Someone sensed with no distance measured is a reading, kept with no distance.</summary>
    [Test]
    public void SomeoneSensedWithNoDistance_IsKept() =>
        Assert.That(new RadarReading(true, null), Has.Property(nameof(RadarReading.Metres)).Null);

    /// <summary>Nobody there is always at 0 metres, so nobody at no distance is refused, naming the distance.</summary>
    [Test]
    public void NobodyWithNoDistance_IsRefused()
    {
        var refusal = Assert.Throws<ArgumentException>(() => _ = new RadarReading(false, null));

        Assert.That(refusal.ParamName, Is.EqualTo(nameof(RadarReading.Metres)));
    }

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

    /// <summary>
    /// Someone with no distance travels with its distance written as null, never as 0, and reads back as it was
    /// written.
    /// </summary>
    [Test]
    public void NoDistance_IsWrittenAsNull_AndReadsBack()
    {
        var reading = new RadarReading(true, null);

        var json = JsonSerializer.Serialize(reading, JsonSerializerOptions.Web);

        Assert.Multiple(() =>
        {
            Assert.That(json, Is.EqualTo("""{"detected":true,"metres":null}"""));
            Assert.That(JsonSerializer.Deserialize<RadarReading>(json, JsonSerializerOptions.Web), Is.EqualTo(reading));
        });
    }
}
