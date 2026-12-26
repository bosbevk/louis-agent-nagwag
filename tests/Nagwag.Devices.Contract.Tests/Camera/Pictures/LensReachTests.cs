using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Devices.Contract.Tests.Camera.Pictures;

/// <summary>
/// A lens may be sent anywhere from far away to its nearest distance, both ends included, and nowhere else.
/// </summary>
public sealed class LensReachTests
{
    /// <summary>Both ends of the reach and what lies between are allowed.</summary>
    [TestCase(0)]
    [TestCase(2.5)]
    [TestCase(10)]
    public void ADistanceInsideTheReach_IsAllowed(double lensDioptres) =>
        Assert.That(new LensReach(10).Allows(lensDioptres), Is.True);

    /// <summary>A distance past either end isn't allowed, and neither is one that is no finite number.</summary>
    [TestCase(-0.1)]
    [TestCase(10.1)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void ADistanceOutsideTheReach_IsNotAllowed(double lensDioptres) =>
        Assert.That(new LensReach(10).Allows(lensDioptres), Is.False);

    /// <summary>A reach whose nearest distance isn't a finite number above 0 can't be made.</summary>
    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    public void AReachToNoRealDistance_IsRefused(double nearestDioptres) =>
        Assert.That(() => new LensReach(nearestDioptres),
            Throws.TypeOf<ArgumentOutOfRangeException>().With
                .Property(nameof(ArgumentOutOfRangeException.ParamName)).EqualTo(nameof(LensReach.NearestDioptres)));
}
