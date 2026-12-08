using LouisAgent.Choices;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Contract.Tests.Aim;

/// <summary>
/// A head's reach is a pan range and a tilt range: an aim is allowed only inside both, and each axis answers its own
/// range. Home is both axes at 0, and each axis travels by its own name.
/// </summary>
public class AimReachTests
{
    /// <summary>A reach with no symmetry on either axis, so an axis read as the other shows.</summary>
    private static readonly AimReach Reach = new(new AngleRange(-30, 20), new AngleRange(-10, 25));

    /// <summary>Each corner and home are inside both ranges.</summary>
    [TestCase(-30, -10)]
    [TestCase(20, 25)]
    [TestCase(-30, 25)]
    [TestCase(20, -10)]
    [TestCase(0, 0)]
    public void AnAimInsideBothRanges_IsAllowed(int pan, int tilt) =>
        Assert.That(Reach.Allows(new AimAngles(pan, tilt)), Is.True);

    /// <summary>One degree past each of the four ends is refused, the other axis well inside.</summary>
    [TestCase(-31, 0)]
    [TestCase(21, 0)]
    [TestCase(0, -11)]
    [TestCase(0, 26)]
    public void AnAimPastAnyEnd_IsRefused(int pan, int tilt) =>
        Assert.That(Reach.Allows(new AimAngles(pan, tilt)), Is.False);

    /// <summary>Each axis answers its own range, never the other's.</summary>
    [Test]
    public void EachAxis_AnswersItsOwnRange()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Reach.For(AimAxis.Pan), Is.EqualTo(new AngleRange(-30, 20)));
            Assert.That(Reach.For(AimAxis.Tilt), Is.EqualTo(new AngleRange(-10, 25)));
        });
    }

    /// <summary>
    /// The nearest aim the reach allows keeps each axis inside its range as it is, and brings each one outside to its
    /// own range's nearest end, the two axes apart.
    /// </summary>
    [TestCase(10, 5, 10, 5)]
    [TestCase(-30, 25, -30, 25)]
    [TestCase(40, 5, 20, 5)]
    [TestCase(10, -40, 10, -10)]
    [TestCase(-90, 90, -30, 25)]
    public void TheNearestAllowedAim_BringsEachAxisToItsOwnRange(int pan, int tilt, int nearestPan, int nearestTilt) =>
        Assert.That(Reach.Nearest(new AimAngles(pan, tilt)), Is.EqualTo(new AimAngles(nearestPan, nearestTilt)));

    /// <summary>An aim answers each axis's own angle, and changes one axis while keeping the other.</summary>
    [Test]
    public void AnAim_AnswersAndChangesEachAxisOnItsOwn()
    {
        var aim = new AimAngles(12, -7);

        Assert.Multiple(() =>
        {
            Assert.That(aim.On(AimAxis.Pan), Is.EqualTo(12));
            Assert.That(aim.On(AimAxis.Tilt), Is.EqualTo(-7));
            Assert.That(aim.With(AimAxis.Pan, 30), Is.EqualTo(new AimAngles(30, -7)));
            Assert.That(aim.With(AimAxis.Tilt, 4), Is.EqualTo(new AimAngles(12, 4)));
        });
    }

    /// <summary>Home faces 0 on both axes.</summary>
    [Test]
    public void Home_IsZeroOnBothAxes() =>
        Assert.That(AimAngles.Home, Is.EqualTo(new AimAngles(0, 0)));

    /// <summary>The pan travels as pan and the tilt as tilt.</summary>
    [TestCase(AimAxis.Pan, "pan")]
    [TestCase(AimAxis.Tilt, "tilt")]
    public void EachAxis_TravelsByItsOwnName(AimAxis axis, string name) =>
        Assert.That(axis.Wire(), Is.EqualTo(name));
}
