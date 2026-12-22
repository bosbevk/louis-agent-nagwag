using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Contract.Tests.Aim;

/// <summary>
/// An axis turns anywhere in its range, both ends included, and not a degree past either end; an angle past an end
/// is brought to the nearer end. A range of one angle says it is fixed.
/// </summary>
public class AngleRangeTests
{
    /// <summary>The camera eye's range on each axis: 70 degrees of travel, centred on its home angle.</summary>
    private static readonly AngleRange EyeRange = new(-35, 35);

    /// <summary>Both ends and the home angle are angles the axis may face.</summary>
    [TestCase(-35)]
    [TestCase(0)]
    [TestCase(35)]
    public void AnAngleInTheRange_IsAllowed(int degrees) =>
        Assert.That(EyeRange.Allows(degrees), Is.True);

    /// <summary>One degree past either end is refused.</summary>
    [TestCase(-36)]
    [TestCase(36)]
    public void AnAnglePastAnEnd_IsRefused(int degrees) =>
        Assert.That(EyeRange.Allows(degrees), Is.False);

    /// <summary>A range whose lowest angle is above its highest can't be made, and says which end is wrong.</summary>
    [Test]
    public void ABackwardsRange_CantBeMade()
    {
        var refusal = Assert.Throws<ArgumentOutOfRangeException>(() => _ = new AngleRange(35, -35));

        Assert.That(refusal.ParamName, Is.EqualTo(nameof(AngleRange.MinDegrees)));
    }

    /// <summary>A range that holds one angle is fixed, and one with any travel isn't, a single degree too.</summary>
    [TestCase(0, 0, true)]
    [TestCase(-35, 35, false)]
    [TestCase(0, 1, false)]
    public void ARangeOfOneAngle_IsFixed_AndOneWithTravelIsNot(int min, int max, bool isFixed) =>
        Assert.That(new AngleRange(min, max).IsFixed, Is.EqualTo(isFixed));

    /// <summary>An angle inside the range, its ends included, is its own nearest.</summary>
    [TestCase(-35)]
    [TestCase(-10)]
    [TestCase(0)]
    [TestCase(35)]
    public void AnAngleInTheRange_IsItsOwnNearest(int degrees) =>
        Assert.That(EyeRange.Nearest(degrees), Is.EqualTo(degrees));

    /// <summary>An angle past an end, by one degree or by many, is brought to that end.</summary>
    [TestCase(-36, -35)]
    [TestCase(-90, -35)]
    [TestCase(36, 35)]
    [TestCase(90, 35)]
    public void AnAnglePastAnEnd_IsBroughtToThatEnd(int degrees, int nearest) =>
        Assert.That(EyeRange.Nearest(degrees), Is.EqualTo(nearest));
}
