using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.ScriptedRpicamStill;

/// <summary>
/// What the stand-in does once started, named by the test in an environment variable: a still, a failure, nothing,
/// too much, junk, a hang, a flood of errors, a camera another process holds, or a still with its metadata after it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum RpicamScenario
{
    /// <summary>Writes a whole JPEG, bigger than a pipe holds, and exits cleanly.</summary>
    [WireName("jpeg")] Jpeg,

    /// <summary>Writes an error as the utility does and exits 255, its code for every failure.</summary>
    [WireName("exit_failure")] ExitFailure,

    /// <summary>Writes nothing and exits cleanly.</summary>
    [WireName("no_output")] NoOutput,

    /// <summary>Writes without end, and once the reader goes it sleeps until it is killed.</summary>
    [WireName("oversized")] Oversized,

    /// <summary>Writes the JPEG's length of bytes without its start and end markers, and exits cleanly.</summary>
    [WireName("not_jpeg")] NotJpeg,

    /// <summary>Writes an error and no still, then sleeps until it is killed.</summary>
    [WireName("hang")] Hang,

    /// <summary>Writes far more errors than a pipe holds, then a whole JPEG, and exits cleanly.</summary>
    [WireName("stderr_flood")] StderrFlood,

    /// <summary>Fails as the utility does when another process holds the camera, and exits 255.</summary>
    [WireName("camera_held")] CameraHeld,

    /// <summary>Writes a whole JPEG, then its metadata as text with the sensor's time, and exits cleanly.</summary>
    [WireName("jpeg_with_metadata")] JpegWithMetadata,

    /// <summary>Writes a whole JPEG, then its metadata with a time no reader can read, and exits cleanly.</summary>
    [WireName("junk_metadata")] JunkMetadata,

    /// <summary>Writes a JPEG holding a thumbnail's own end marker, then its metadata, and exits cleanly.</summary>
    [WireName("thumbnail_then_metadata")] ThumbnailThenMetadata,

    /// <summary>Writes a whole JPEG, then more metadata than a pipe holds, the time last, and exits.</summary>
    [WireName("long_metadata")] LongMetadata
}
