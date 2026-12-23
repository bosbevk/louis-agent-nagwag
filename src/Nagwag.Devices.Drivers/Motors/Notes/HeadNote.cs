using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Drivers.Motors.Notes;

/// <summary>
/// One turn of the head, once it has ended: how and when it ended, the aim it was asked for, how long it took, and
/// where each motor came to stand.
/// </summary>
public sealed record HeadNote(
    HeadFinding Finding,
    DateTimeOffset EndedUtc,
    AimAngles Asked,
    TimeSpan Took,
    HeadNote.Motor Pan,
    HeadNote.Motor Tilt)
{
    /// <summary>
    /// How often one motor's pulse was trimmed, and where it stood still: its angle wire's volts, and the head's
    /// degrees from home they mean. A turn that ended with nobody knowing that has neither.
    /// </summary>
    public sealed record Motor(double? SettledVolts, double? SettledDegrees, int Trims);
}
