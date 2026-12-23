using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Motors.Notes;

/// <summary>
/// How one start or one turn of the head ended, and when, with where each motor came to stand. Or one fault found while
/// the head held, with the time it was found and nothing of where the motors stand.
/// </summary>
public sealed record HeadNote(HeadFinding Finding, DateTimeOffset EndedUtc, HeadNote.Motor Pan, HeadNote.Motor Tilt)
{
    /// <summary>
    /// What was wrong, as its caller was told when there was one. None when nothing was, or when the caller gave up.
    /// </summary>
    public PartReason? Reason { get; init; }

    /// <summary>
    /// The axis of the motor whose fault alone that was, or none when it was the head's, its supply's or both motors'.
    /// </summary>
    public AimAxis? Axis { get; init; }

    /// <summary>The aim a turn was asked for, and none for a start.</summary>
    public AimAngles? Asked { get; init; }

    /// <summary>How long a turn took, and none for a start.</summary>
    public TimeSpan? Took { get; init; }

    /// <summary>
    /// How long the switch in the motors' supply took to open at a start, from its last edge to the first of the two
    /// looks in a row that found the power gone. None for a turn, and for a start in which nobody saw that.
    /// </summary>
    public TimeSpan? SwitchOpenedAfter { get; init; }

    /// <summary>The note of this fault, which the loop found at this time while the head held.</summary>
    internal static HeadNote Of(HeadFault fault, DateTimeOffset foundUtc)
    {
        var notSaid = new Motor(null, null, 0);
        return new HeadNote(HeadFinding.FaultWhileHolding, foundUtc, notSaid, notSaid)
        {
            Reason = fault.Reason,
            Axis = fault.Axis
        };
    }

    /// <summary>
    /// How often one motor's pulse was trimmed, and where it stood still: its angle wire's volts, and the head's
    /// degrees from home they mean. When nobody knew that as the note was made, it has neither.
    /// </summary>
    public sealed record Motor(double? SettledVolts, double? SettledDegrees, int Trims)
    {
        /// <summary>
        /// A motor that speaks like this and stood still here, or nobody knows where, after these trims.
        /// </summary>
        public static Motor Of(MotorCalibration calibration, double? settledDegrees, int trims) =>
            new(settledDegrees is { } known ? calibration.VoltsAt(known) : null, settledDegrees, trims);
    }
}
