using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Drivers.Motors.Hardware;

/// <summary>
/// How one axis's motor speaks: which volts its angle wire gives, and which pulse it wants, at each angle of the head.
/// Ask it for a pulse, or for the angle some volts mean; volts its motor can't give are no angle.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record MotorCalibration
{
    /// <summary>How far past an end the wire may read and still mean an angle.</summary>
    private const double MarginVolts = 0.10;

    /// <summary>The most any motor's wire can give; more means the wire touches something else.</summary>
    private const double HighestVolts = 3.40;

    /// <summary>The smallest change the angle chip can tell, which one degree must be more than.</summary>
    private const double SmallestStepVolts = 0.000125;

    /// <summary>The decimals of a volt that a microvolt takes.</summary>
    private const int MicrovoltDecimals = 6;

    /// <summary>
    /// The maker's sheet for a bare motor, until each fitted one is measured. It is never right for an axis that turns
    /// the head through gears.
    /// </summary>
    public static MotorCalibration Provisional { get; } = new(
        new Point(0, 0, new PulseWidth(500)), new Point(180, 3.3, new PulseWidth(2500)),
        firstEndVolts: 0, secondEndVolts: 3.3, homeDegrees: 90);

    /// <summary>
    /// A calibration from two measured points, the wire's reading at the motor's two ends, in either order, and the
    /// angle, on the points' own scale, that is the head's home; or a refusal naming the one that can't be.
    /// </summary>
    public MotorCalibration(Point first, Point second, double firstEndVolts, double secondEndVolts, double homeDegrees)
    {
        // Two points at one angle, or with one pulse, say nothing of the angles between them. Volts and pulse may each
        // rise or fall as the angle rises, so only how far apart they are counts.
        double degreesApart = Math.Abs(second.Degrees - first.Degrees);
        if (degreesApart == 0 || second.Pulse == first.Pulse) throw new ArgumentOutOfRangeException(nameof(second));
        if (Math.Abs(second.Volts - first.Volts) <= degreesApart * SmallestStepVolts)
            throw new ArgumentOutOfRangeException(nameof(second));

        if (!AreAMotors(firstEndVolts)) throw new ArgumentOutOfRangeException(nameof(firstEndVolts));
        if (!AreAMotors(secondEndVolts)) throw new ArgumentOutOfRangeException(nameof(secondEndVolts));
        if (!double.IsFinite(homeDegrees)) throw new ArgumentOutOfRangeException(nameof(homeDegrees));

        First = first;
        Second = second;
        FirstEndVolts = firstEndVolts;
        SecondEndVolts = secondEndVolts;
        HomeDegrees = homeDegrees;
    }

    /// <summary>One measured point.</summary>
    public Point First { get; }

    /// <summary>The other measured point.</summary>
    public Point Second { get; }

    /// <summary>What the angle wire reads at one end of the motor's travel.</summary>
    public double FirstEndVolts { get; }

    /// <summary>What the angle wire reads at the other end.</summary>
    public double SecondEndVolts { get; }

    /// <summary>The angle on the points' scale at which the head faces home.</summary>
    public double HomeDegrees { get; }

    /// <summary>The pulse that turns the head this many degrees from home, refused when no motor takes one.</summary>
    public PulseWidth PulseAt(double degreesFromHome) => new(MicrosecondsAt(degreesFromHome));

    /// <summary>How many degrees from home the head stands once it has followed this pulse.</summary>
    public double DegreesAt(PulseWidth pulse) =>
        DegreesBetween(First.Pulse.Microseconds, Second.Pulse.Microseconds, pulse.Microseconds);

    /// <summary>How many degrees the head turns when the pulse changes by this many microseconds, either way.</summary>
    public double DegreesOf(double microseconds) =>
        Math.Abs(microseconds * (Second.Degrees - First.Degrees) /
                 (Second.Pulse.Microseconds - First.Pulse.Microseconds));

    /// <summary>The volts the angle wire gives with the head this many degrees from home.</summary>
    public double VoltsAt(double degreesFromHome) => ValueBetween(First.Volts, Second.Volts, degreesFromHome);

    /// <summary>The head's degrees from home that these volts mean, unless the motor can't have given them.</summary>
    public bool TryReadDegrees(double volts, out double degreesFromHome)
    {
        degreesFromHome = DegreesBetween(First.Volts, Second.Volts, volts);

        // Rounded to a microvolt, so volts exactly at the margin or at the most a motor gives still mean an angle.
        return double.IsFinite(volts) && VoltsPastTheEnds(volts) <= MarginVolts &&
               Math.Round(volts, MicrovoltDecimals) <= HighestVolts;
    }

    /// <summary>
    /// Whether the wire can be read across the whole reach, with room left before the motor's ends for a reading that
    /// is a little off.
    /// </summary>
    public bool CanRead(AngleRange reach) =>
        VoltsPastTheEnds(VoltsAt(reach.MinDegrees)) <= -MarginVolts &&
        VoltsPastTheEnds(VoltsAt(reach.MaxDegrees)) <= -MarginVolts;

    /// <summary>Whether a pulse exists that turns the head this many degrees from home.</summary>
    public bool CanDriveAt(double degreesFromHome) => PulseWidth.IsPossible(MicrosecondsAt(degreesFromHome));

    /// <summary>Whether a pulse exists for every angle of the reach and this many degrees beyond it.</summary>
    public bool CanDrive(AngleRange reach, double degreesBeyond) =>
        CanDriveAt(reach.MinDegrees - degreesBeyond) && CanDriveAt(reach.MaxDegrees + degreesBeyond);

    /// <summary>Whether these are volts a motor's wire can give.</summary>
    private static bool AreAMotors(double volts) => volts is >= 0 and <= HighestVolts;

    /// <summary>The pulse's length at this angle, whether or not a motor takes it.</summary>
    private double MicrosecondsAt(double degreesFromHome) =>
        ValueBetween(First.Pulse.Microseconds, Second.Pulse.Microseconds, degreesFromHome);

    /// <summary>How far outside the motor's two ends these volts lie, less than nothing when they are inside.</summary>
    private double VoltsPastTheEnds(double volts)
    {
        double lowest = Math.Min(FirstEndVolts, SecondEndVolts);
        double highest = Math.Max(FirstEndVolts, SecondEndVolts);

        return Math.Round(Math.Max(lowest - volts, volts - highest), MicrovoltDecimals);
    }

    /// <summary>A quantity at this angle, on the straight line through its values at the two points.</summary>
    private double ValueBetween(double atFirst, double atSecond, double degreesFromHome)
    {
        double share = (degreesFromHome + HomeDegrees - First.Degrees) / (Second.Degrees - First.Degrees);

        return atFirst + share * (atSecond - atFirst);
    }

    /// <summary>The angle at which that same line reaches this value.</summary>
    private double DegreesBetween(double atFirst, double atSecond, double value)
    {
        double share = (value - atFirst) / (atSecond - atFirst);

        return First.Degrees + share * (Second.Degrees - First.Degrees) - HomeDegrees;
    }

    /// <summary>
    /// What was measured at one angle of the head: the angle wire's volts and the pulse that holds it there.
    /// </summary>
    public sealed record Point
    {
        /// <summary>A measured point, or a refusal of volts no motor's wire gives.</summary>
        public Point(double degrees, double volts, PulseWidth pulse)
        {
            if (!double.IsFinite(degrees)) throw new ArgumentOutOfRangeException(nameof(degrees));
            if (!AreAMotors(volts)) throw new ArgumentOutOfRangeException(nameof(volts));

            Degrees = degrees;
            Volts = volts;
            Pulse = pulse;
        }

        /// <summary>The head's angle there, on the scale both points share.</summary>
        public double Degrees { get; }

        /// <summary>What the angle wire read.</summary>
        public double Volts { get; }

        /// <summary>The pulse that held the head there.</summary>
        public PulseWidth Pulse { get; }
    }
}
