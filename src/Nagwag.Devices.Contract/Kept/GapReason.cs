using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Kept;

/// <summary>
/// Why a number has no photo, by the name it travels by. None of them says that nobody was there.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum GapReason
{
    /// <summary>It made room for a newer one before it was let go by its age.</summary>
    [WireName("queue_full")] QueueFull,

    /// <summary>It was held for as long as a photo may be.</summary>
    [WireName("too_old")] TooOld,

    /// <summary>It was larger than all the room there is.</summary>
    [WireName("too_large")] TooLarge,

    /// <summary>The Eye couldn't put its strip on, or not in time, and no photo goes out without one.</summary>
    [WireName("strip_failed")] StripFailed,

    /// <summary>Photos came faster than the Eye could put their strips on, so it made way for newer ones.</summary>
    [WireName("strips_behind")] StripsBehind,

    /// <summary>The camera was closed when it was due.</summary>
    [WireName("camera_closed")] CameraClosed,

    /// <summary>The camera was still opening when it was due, which is no fault and no loss.</summary>
    [WireName("camera_opening")] CameraOpening,

    /// <summary>The camera wouldn't open, or was open and gave none.</summary>
    [WireName("camera_failed")] CameraFailed,

    /// <summary>The camera was too warm, or nobody could tell how warm it was.</summary>
    [WireName("heat")] Heat,

    /// <summary>It is gone, and too many others went since for the Eye to still know why.</summary>
    [WireName("reason_forgotten")] ReasonForgotten
}
