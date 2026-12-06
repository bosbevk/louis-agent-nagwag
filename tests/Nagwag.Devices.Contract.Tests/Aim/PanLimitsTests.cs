using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Contract.Tests.Aim;

/// <summary>
/// A pan mount turns anywhere in its range, both ends included, and not a degree past either end.
/// </summary>
public class PanLimitsTests
{
    /// <summary>The camera eye's range: 70 degrees of travel, centred on straight ahead.</summary>
    private static readonly PanLimits EyeRange = new(-35, 35);

    /// <summary>Both ends and straight ahead are angles the mount may face.</summary>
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
        var refusal = Assert.Throws<ArgumentOutOfRangeException>(() => _ = new PanLimits(35, -35));

        Assert.That(refusal.ParamName, Is.EqualTo(nameof(PanLimits.MinDegrees)));
    }
}
