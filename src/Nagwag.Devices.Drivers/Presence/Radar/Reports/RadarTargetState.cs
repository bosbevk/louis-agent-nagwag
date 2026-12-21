namespace Nagwag.Devices.Drivers.Presence.Radar.Reports;

/// <summary>
/// What the radar says it sees in a report: nobody, someone moving, someone still, or both, or one of the three
/// states of its own noise detection, when it is busy measuring the empty room and sees no one.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum RadarTargetState
{
    /// <summary>Nobody there.</summary>
    None = 0x00,

    /// <summary>Someone moving.</summary>
    Moving = 0x01,

    /// <summary>Someone standing or sitting still.</summary>
    Still = 0x02,

    /// <summary>Someone moving and someone still.</summary>
    MovingAndStill = 0x03,

    /// <summary>The radar is measuring the room's background noise.</summary>
    NoiseDetecting = 0x04,

    /// <summary>The radar finished measuring the room's background noise.</summary>
    NoiseDetectionSucceeded = 0x05,

    /// <summary>The radar couldn't measure the room's background noise.</summary>
    NoiseDetectionFailed = 0x06
}
