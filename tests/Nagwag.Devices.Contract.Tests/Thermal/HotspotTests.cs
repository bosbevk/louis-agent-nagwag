using Nagwag.Devices.Contract.Thermal;

namespace Nagwag.Devices.Contract.Tests.Thermal;

/// <summary>
/// A hotspot lies on the thermal sensor's 32 by 24 grid, whole: it starts on the grid, covers at least one cell, and
/// doesn't reach past the last column or the last row.
/// </summary>
public class HotspotTests
{
    /// <summary>A person's warmth, as the sensor reads it at its peak.</summary>
    private const double Warm = 34.5;

    /// <summary>The whole grid, a single cell in each far corner, and one in the middle are all kept.</summary>
    [TestCase(0, 0, 32, 24)]
    [TestCase(0, 0, 1, 1)]
    [TestCase(31, 23, 1, 1)]
    [TestCase(10, 8, 4, 6)]
    public void AHotspotOnTheGrid_IsKept(int column, int row, int width, int height)
    {
        var hotspot = new Hotspot(column, row, width, height, Warm);

        Assert.That(hotspot, Is.EqualTo(new Hotspot(column, row, width, height, Warm)));
    }

    /// <summary>
    /// One that reaches past a column or a row edge, covers less than a cell, or starts off the grid is refused,
    /// naming the value that's wrong.
    /// </summary>
    [TestCase(31, 0, 2, 1, nameof(Hotspot.Width))]
    [TestCase(0, 23, 1, 2, nameof(Hotspot.Height))]
    [TestCase(32, 0, 1, 1, nameof(Hotspot.Width))]
    [TestCase(0, 0, 0, 1, nameof(Hotspot.Width))]
    [TestCase(0, 0, 1, 0, nameof(Hotspot.Height))]
    [TestCase(-1, 0, 1, 1, nameof(Hotspot.Column))]
    [TestCase(0, -1, 1, 1, nameof(Hotspot.Row))]
    public void AHotspotOffTheGrid_IsRefused(int column, int row, int width, int height, string wrong)
    {
        var refusal =
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Hotspot(column, row, width, height, Warm));

        Assert.That(refusal.ParamName, Is.EqualTo(wrong));
    }

    /// <summary>A peak of 0, below it and a hot one are all temperatures, and are kept.</summary>
    [TestCase(0.0)]
    [TestCase(-12.5)]
    [TestCase(Warm)]
    [TestCase(120.0)]
    public void AFinitePeak_IsKept(double peakCelsius) =>
        Assert.That(new Hotspot(0, 0, 1, 1, peakCelsius).PeakCelsius, Is.EqualTo(peakCelsius));

    /// <summary>A peak that isn't a number, or is endless either way, is refused, saying the peak is wrong.</summary>
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void APeakThatIsntFinite_IsRefused(double peakCelsius)
    {
        var refusal = Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Hotspot(0, 0, 1, 1, peakCelsius));

        Assert.That(refusal.ParamName, Is.EqualTo(nameof(Hotspot.PeakCelsius)));
    }
}
