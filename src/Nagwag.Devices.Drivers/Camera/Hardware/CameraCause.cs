using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.Camera.Hardware;

/// <summary>
/// Why a capture failed, as a code the driver turns into the module's health and the program logs in its own words:
/// the child couldn't start, failed, met a camera another process holds, found no memory for its pictures,
/// gave a JPEG too big, not whole or with a time that can't be right, ran past its time, couldn't be read, or couldn't
/// be reaped.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum CameraCause
{
    /// <summary>The capture's program couldn't start: missing, not runnable, or no room for another process.</summary>
    [WireName("start_failed")] StartFailed,

    /// <summary>The program ended with a failing exit code, for a reason it didn't name as a held camera.</summary>
    [WireName("exit_failed")] ExitFailed,

    /// <summary>The program failed because another process holds the camera.</summary>
    [WireName("held_elsewhere")] HeldElsewhere,

    /// <summary>The board had no room left of the memory the camera's pictures need, so the program ended.</summary>
    [WireName("no_camera_memory")] NoCameraMemory,

    /// <summary>What the program gave is no whole JPEG: empty, too small, or without its start or end marker.</summary>
    [WireName("jpeg_invalid")] JpegInvalid,

    /// <summary>The program gave more than the working cap, so it was killed as soon as the extra byte came.</summary>
    [WireName("jpeg_oversized")] JpegOversized,

    /// <summary>The picture's own time is missing, can't be read or is later than now.</summary>
    [WireName("time_invalid")] TimeInvalid,

    /// <summary>The program ran past the capture's own time, so it was killed.</summary>
    [WireName("timed_out")] TimedOut,

    /// <summary>Reading the still went wrong in a way no other cause names; the program is gone all the same.</summary>
    [WireName("read_failed")] ReadFailed,

    /// <summary>The program was killed but didn't end within the reap bound, so it may still hold the camera.</summary>
    [WireName("unreapable")] Unreapable
}
