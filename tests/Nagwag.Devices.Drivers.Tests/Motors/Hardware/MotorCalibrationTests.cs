using Nagwag.Devices.Drivers.Motors.Hardware;
using Point = Nagwag.Devices.Drivers.Motors.Hardware.MotorCalibration.Point;

namespace Nagwag.Devices.Drivers.Tests.Motors.Hardware;

/// <summary>
/// An axis's calibration turns volts and pulses into the head's angle and back, and refuses what can't be.
/// </summary>
public sealed class MotorCalibrationTests
{
    /// <summary>
    /// Volts up to a tenth of a volt past either end are still an angle, and more than that are none: the wire is loose
    /// or cut. Each axis goes by its own ends.
    /// </summary>
    [Test]
    public void VoltsPastTheEndsByMoreThanTheMargin_AreOutOfRange()
    {
        var pan = Rising(firstEndVolts: 0.40, secondEndVolts: 2.50);
        var tilt = Rising(firstEndVolts: 0.60, secondEndVolts: 2.00);

        Assert.Multiple(() =>
        {
            Assert.That(IsAnAngle(pan, 0.30), Is.True);
            Assert.That(IsAnAngle(pan, 0.29), Is.False);
            Assert.That(IsAnAngle(pan, 2.60), Is.True);
            Assert.That(IsAnAngle(pan, 2.61), Is.False);
            Assert.That(IsAnAngle(pan, 1.45), Is.True);
            Assert.That(IsAnAngle(tilt, 0.50), Is.True);
            Assert.That(IsAnAngle(tilt, 0.49), Is.False);
            Assert.That(IsAnAngle(tilt, 2.10), Is.True);
            Assert.That(IsAnAngle(tilt, 2.11), Is.False);
            Assert.That(IsAnAngle(pan, double.NaN), Is.False);
        });
    }

    /// <summary>Volts above 3.40 are no motor's, even where the margin past a high end would still take them.</summary>
    [Test]
    public void VoltsAboveWhatAnyMotorGives_AreOutOfRange()
    {
        var high = Rising(firstEndVolts: 0.40, secondEndVolts: 3.35);

        Assert.Multiple(() =>
        {
            Assert.That(IsAnAngle(high, 3.40), Is.True);
            Assert.That(IsAnAngle(high, 3.41), Is.False);
        });
    }

    /// <summary>
    /// An axis turned through gears, whose volts and pulse fall as the head's angle rises, gives the pulse and the
    /// angle its two points say, and its margin lies outside its ends too.
    /// </summary>
    [Test]
    public void ACalibrationThatFalls_HoldsAGearedAxis()
    {
        var geared = HeadSamples.GearedAxis();
        var narrow = HeadSamples.GearedAxis(firstEndVolts: 2.50, secondEndVolts: 0.40);

        Assert.Multiple(() =>
        {
            Assert.That(() => HeadSamples.Limits(geared), Throws.Nothing);
            Assert.That(geared.PulseAt(35).Microseconds, Is.EqualTo(722).Within(0.5));
            Assert.That(geared.DegreesAt(new PulseWidth(722)), Is.EqualTo(35).Within(0.5));
            Assert.That(ReadDegrees(geared, 0.367), Is.EqualTo(35).Within(0.5));
            Assert.That(IsAnAngle(narrow, 0.30), Is.True);
            Assert.That(IsAnAngle(narrow, 0.29), Is.False);
            Assert.That(IsAnAngle(narrow, 2.60), Is.True);
            Assert.That(IsAnAngle(narrow, 2.61), Is.False);
        });
    }

    /// <summary>
    /// Every angle is counted from the head's home, wherever home lies on the points' scale, in the pulse, in the
    /// volts, in the angle a pulse stands for and in the angle volts mean.
    /// </summary>
    [Test]
    public void EveryAngle_IsCountedFromHome()
    {
        var bare = MotorCalibration.Provisional;
        var offCentre = HeadSamples.GearedAxis(homeDegrees: 3);

        Assert.Multiple(() =>
        {
            Assert.That(bare.PulseAt(0).Microseconds, Is.EqualTo(1500).Within(0.001));
            Assert.That(bare.PulseAt(35).Microseconds, Is.EqualTo(1888.889).Within(0.001));
            Assert.That(bare.DegreesAt(new PulseWidth(1500)), Is.EqualTo(0).Within(0.001));
            Assert.That(ReadDegrees(bare, 1.65), Is.EqualTo(0).Within(0.001));
            Assert.That(ReadDegrees(bare, 0), Is.EqualTo(-90).Within(0.001));
            Assert.That(offCentre.PulseAt(0).Microseconds, Is.EqualTo(1433.333).Within(0.001));
            Assert.That(offCentre.DegreesAt(new PulseWidth(1500)), Is.EqualTo(-3).Within(0.001));
            Assert.That(ReadDegrees(offCentre, 1.65), Is.EqualTo(-3).Within(0.001));
            Assert.That(bare.VoltsAt(35), Is.EqualTo(2.2917).Within(0.0001));
            Assert.That(offCentre.VoltsAt(-3), Is.EqualTo(1.65).Within(0.0001));
        });
    }

    /// <summary>
    /// A motor can be driven to an angle only when its own pulse for it exists, the longest and the shortest counted. A
    /// geared axis runs out of pulses sooner than a bare one.
    /// </summary>
    [Test]
    public void AnAngleNoPulseStandsFor_CantBeDrivenTo()
    {
        var bare = MotorCalibration.Provisional;
        var geared = HeadSamples.GearedAxis();

        Assert.Multiple(() =>
        {
            Assert.That(bare.CanDriveAt(90), Is.True);
            Assert.That(bare.CanDriveAt(90.1), Is.False);
            Assert.That(bare.CanDriveAt(-90), Is.True);
            Assert.That(bare.CanDriveAt(-90.1), Is.False);
            Assert.That(geared.CanDriveAt(44.9), Is.True);
            Assert.That(geared.CanDriveAt(45.1), Is.False);
        });
    }

    /// <summary>
    /// A change of the pulse stands for as many degrees whichever way it goes, and whichever way the axis's pulse runs.
    /// A geared axis turns less for the same change.
    /// </summary>
    [Test]
    public void AChangeOfThePulse_StandsForTheSameDegreesEitherWay()
    {
        var bare = MotorCalibration.Provisional;
        var geared = HeadSamples.GearedAxis();

        Assert.Multiple(() =>
        {
            Assert.That(bare.DegreesOf(5), Is.EqualTo(0.45).Within(0.001));
            Assert.That(bare.DegreesOf(-5), Is.EqualTo(0.45).Within(0.001));
            Assert.That(geared.DegreesOf(5), Is.EqualTo(0.225).Within(0.001));
        });
    }

    /// <summary>
    /// A calibration that can't be is refused, naming what is wrong: volts no motor gives, a pulse no motor takes, or
    /// two points too close to tell one degree from the next.
    /// </summary>
    [Test]
    public void ACalibrationThatDoesntHoldTogether_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Rising(firstEndVolts: -0.01), Refuses("firstEndVolts"));
            Assert.That(() => Rising(secondEndVolts: 3.41), Refuses("secondEndVolts"));
            Assert.That(() => Rising(firstEndVolts: double.NaN), Refuses("firstEndVolts"));
            Assert.That(() => new Point(0, -0.01, new PulseWidth(500)), Refuses("volts"));
            Assert.That(() => new Point(0, 3.41, new PulseWidth(500)), Refuses("volts"));
            Assert.That(() => new Point(double.NaN, 1, new PulseWidth(500)), Refuses("degrees"));
            Assert.That(() => new PulseWidth(499.9), Refuses("microseconds"));
            Assert.That(() => new PulseWidth(2500.1), Refuses("microseconds"));
            Assert.That(() => new PulseWidth(double.NaN), Refuses("microseconds"));
            Assert.That(() => Between(new Point(0, 0.5, new PulseWidth(500)), new Point(0, 2.5, new PulseWidth(900))),
                Refuses("second"));
            Assert.That(
                () => Between(new Point(0, 1, new PulseWidth(500)), new Point(180, 1.02, new PulseWidth(2500))),
                Refuses("second"));
            Assert.That(
                () => Between(new Point(0, 0.5, new PulseWidth(900)), new Point(180, 2.5, new PulseWidth(900))),
                Refuses("second"));
            Assert.That(
                () => new MotorCalibration(new Point(0, 0.5, new PulseWidth(500)),
                    new Point(180, 2.5, new PulseWidth(2500)), 0, 3.3, double.NaN), Refuses("homeDegrees"));
        });

    /// <summary>The edges themselves hold: the first and last volts and pulses, and points just wide enough.</summary>
    [Test]
    public void ACalibrationAtItsEdges_IsKept() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => MotorCalibration.Provisional, Throws.Nothing);
            Assert.That(() => Rising(firstEndVolts: 0, secondEndVolts: 3.40), Throws.Nothing);
            Assert.That(() => new Point(0, 3.40, new PulseWidth(2500)), Throws.Nothing);
            Assert.That(
                () => Between(new Point(0, 1, new PulseWidth(500)), new Point(180, 1.03, new PulseWidth(2500))),
                Throws.Nothing);
        });

    /// <summary>A bare motor's calibration with these ends.</summary>
    private static MotorCalibration Rising(double firstEndVolts = 0, double secondEndVolts = 3.3) => new(
        new Point(0, 0, new PulseWidth(500)), new Point(180, 3.3, new PulseWidth(2500)), firstEndVolts,
        secondEndVolts, 90);

    /// <summary>A calibration from these two points, its ends as wide as they go.</summary>
    private static MotorCalibration Between(Point first, Point second) => new(first, second, 0, 3.3, 90);

    /// <summary>Whether the calibration takes these volts for an angle.</summary>
    private static bool IsAnAngle(MotorCalibration calibration, double volts) =>
        calibration.TryReadDegrees(volts, out _);

    /// <summary>The angle these volts mean, or not a number when they mean none.</summary>
    private static double ReadDegrees(MotorCalibration calibration, double volts) =>
        calibration.TryReadDegrees(volts, out var degrees) ? degrees : double.NaN;

    /// <summary>A refusal that names this part of the calibration.</summary>
    private static NUnit.Framework.Constraints.IResolveConstraint Refuses(string part) =>
        Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo(part);
}
