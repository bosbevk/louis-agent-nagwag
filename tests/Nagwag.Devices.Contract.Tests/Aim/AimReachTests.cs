using LouisAgent.Choices;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Contract.Tests.Aim;

/// <summary>
/// A head's reach is a pan range and a tilt range: an aim is allowed only inside both, and each axis answers its own
/// range. A reach with no travel says it is fixed, home is both axes at 0, and each axis travels by its own name.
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

    /// <summary>A reach is fixed only when neither axis can turn: one that can is enough to move the view.</summary>
    [TestCase(0, 0, true)]
    [TestCase(35, 35, false)]
    [TestCase(35, 0, false)]
    [TestCase(0, 35, false)]
    public void AReach_IsFixed_OnlyWhenNeitherAxisCanTurn(int panEnd, int tiltEnd, bool isFixed)
    {
        var reach = new AimReach(new AngleRange(-panEnd, panEnd), new AngleRange(-tiltEnd, tiltEnd));

        Assert.That(reach.IsFixed, Is.EqualTo(isFixed));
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
