using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Loop;
using Nagwag.Devices.Drivers.Tests.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Motors.Loop;

/// <summary>
/// A motor may be held at a reading only when it could have got there from its last one, and only in its axis's reach.
/// </summary>
public sealed class ReadingFitTests
{
    /// <summary>
    /// A reading fits when it lies between the last one and the angle the pulse stands for, or within 6 degrees of
    /// either, whichever way the motor turns.
    /// </summary>
    [TestCase(10, 30, new[] { 4.0, 10, 25 }, new[] { 3.9 })]
    [TestCase(30, 10, new[] { 4.0, 10, 25 }, new[] { 3.9 })]
    [TestCase(10, 18, new[] { 24.0 }, new[] { 24.1 })]
    public void AReadingFits_BetweenTheLastOneAndItsPulse(double last, double pulse, double[] fitting,
        double[] wrong) =>
        AssertFits(HeadLimits.Provisional, AimAxis.Pan, last, pulse, fitting, wrong);

    /// <summary>
    /// A reading more than one degree past the head's reach never fits, however close it lies to the last one or to the
    /// pulse. That degree counts from the reach itself, or holds in a row could walk the head out to its post.
    /// </summary>
    [TestCase(30, 35, new[] { 36.0 }, new[] { 36.1 })]
    [TestCase(-35, 0, new[] { -36.0 }, new[] { -36.1 })]
    [TestCase(39, 35, new double[0], new[] { 39.0 })]
    [TestCase(62, 0, new[] { 36.0 }, new[] { 36.1, 61.8 })]
    public void AReadingPastTheReach_NeverFits(double last, double pulse, double[] fitting, double[] wrong) =>
        AssertFits(HeadLimits.Provisional, AimAxis.Pan, last, pulse, fitting, wrong);

    /// <summary>Each axis goes by its own reach, here a tilt of 20 degrees beside a pan of 35.</summary>
    [TestCase(AimAxis.Pan, new[] { 21.0, 22 }, new double[0])]
    [TestCase(AimAxis.Tilt, new[] { 21.0 }, new[] { 22.0 })]
    public void AReading_IsJudgedByItsOwnAxissReach(AimAxis axis, double[] fitting, double[] wrong)
    {
        var reach = new AimReach(new AngleRange(-35, 35), new AngleRange(-20, 20));

        AssertFits(HeadSamples.Limits(reach: reach), axis, last: 10, pulse: 18, fitting, wrong);
    }

    /// <summary>Holds which of these readings fit on this axis, after this last one and under this pulse.</summary>
    private static void AssertFits(
        HeadLimits limits, AimAxis axis, double last, double pulse, double[] fitting, double[] wrong)
    {
        var fit = new ReadingFit(limits);

        Assert.Multiple(() =>
        {
            foreach (double reading in fitting)
                Assert.That(fit.Fits(axis, reading, last, pulse), Is.True, $"{reading} fits");

            foreach (double reading in wrong)
                Assert.That(fit.Fits(axis, reading, last, pulse), Is.False, $"{reading} doesn't fit");
        });
    }
}
