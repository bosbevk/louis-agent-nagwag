using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Loop;

namespace Nagwag.Devices.Drivers.Tests.Motors.Loop;

/// <summary>
/// A reading may set a pulse only when the motor could have got there from its last one, and never past where the
/// motor was going.
/// </summary>
public sealed class ReadingFitTests
{
    /// <summary>
    /// A reading fits when it lies between the last one and the angle the pulse stands for, or within 6 degrees of
    /// either, whichever way the motor turns. One outside the two holds at the nearer of them.
    /// </summary>
    [TestCase(10, 30, new[] { 4, 10, 25, 36 }, new[] { 10, 10, 25, 30 }, new[] { 3.9, 36.1 })]
    [TestCase(30, 10, new[] { 4, 10, 25, 36 }, new[] { 10, 10, 25, 30 }, new[] { 3.9, 36.1 })]
    [TestCase(10, null, new[] { 4, 10, 16 }, new[] { 10, 10, 10 }, new[] { 3.9, 16.1 })]
    public void AReadingFits_BetweenTheLastOneAndItsPulse(
        double last, double? pulse, int[] fitting, int[] holds, double[] wrong)
    {
        var fit = new ReadingFit(HeadLimits.Provisional);

        Assert.Multiple(() =>
        {
            foreach (var (reading, hold) in fitting.Zip(holds))
            {
                Assert.That(fit.TryFit(reading, last, pulse, out double holdDegrees), Is.True, $"{reading} fits");
                Assert.That(holdDegrees, Is.EqualTo(hold), $"where {reading} holds");
            }

            foreach (double reading in wrong)
                Assert.That(fit.TryFit(reading, last, pulse, out _), Is.False, $"{reading} doesn't fit");
        });
    }
}
