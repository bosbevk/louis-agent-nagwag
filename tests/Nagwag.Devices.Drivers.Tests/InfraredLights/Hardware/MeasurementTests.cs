using Nagwag.Devices.Drivers.InfraredLights.Hardware;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Hardware;

/// <summary>
/// A reading is a finite number or not measured, and one not measured is never above or below anything.
/// </summary>
public sealed class MeasurementTests
{
    /// <summary>A number that isn't finite is no reading.</summary>
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void ANumberThatIsntFinite_IsRefused(double value) =>
        Assert.That(() => Measurement.Of(value),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("value"));

    /// <summary>A reading not taken is neither above nor below a limit, and has no value to ask.</summary>
    [Test]
    public void NotMeasured_IsNeitherAboveNorBelow() =>
        Assert.Multiple(() =>
        {
            Assert.That(Measurement.NotMeasured.IsMeasured, Is.False);
            Assert.That(Measurement.NotMeasured.IsAbove(0), Is.False);
            Assert.That(Measurement.NotMeasured.IsBelow(0), Is.False);
            Assert.That(() => Measurement.NotMeasured.Value, Throws.InvalidOperationException);
        });

    /// <summary>A reading taken compares with a limit strictly.</summary>
    [Test]
    public void AReading_ComparesStrictly() =>
        Assert.Multiple(() =>
        {
            Assert.That(Measurement.Of(85).IsAbove(85), Is.False);
            Assert.That(Measurement.Of(85.1).IsAbove(85), Is.True);
            Assert.That(Measurement.Of(55).IsBelow(55), Is.False);
        });
}
