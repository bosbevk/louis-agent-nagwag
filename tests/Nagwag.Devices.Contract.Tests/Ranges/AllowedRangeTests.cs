using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Devices.Contract.Tests.Ranges;

/// <summary>A range allows both its ends and what lies between, and never a number that isn't one.</summary>
public sealed class AllowedRangeTests
{
    /// <summary>Both ends and what lies between are allowed, and one step past either end is not.</summary>
    [TestCase(2, false)]
    [TestCase(3, true)]
    [TestCase(5, true)]
    [TestCase(9, true)]
    [TestCase(10, false)]
    public void ARange_AllowsBothEnds_AndNothingPastThem(int value, bool allowed) =>
        Assert.That(new AllowedRange<int>(3, 9).Allows(value), Is.EqualTo(allowed));

    /// <summary>NaN and the two infinities are refused even by the widest range of numbers.</summary>
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void ANumberThatIsNoNumber_IsNeverAllowed(double value) =>
        Assert.That(new AllowedRange<double>(double.MinValue, double.MaxValue).Allows(value), Is.False);

    /// <summary>A range says whether its two ends are the same value.</summary>
    [TestCase(3, 3, true)]
    [TestCase(3, 4, false)]
    public void ARangeOfOneValue_SaysSo(int least, int most, bool one) =>
        Assert.That(new AllowedRange<int>(least, most).IsOneValue, Is.EqualTo(one));
}
