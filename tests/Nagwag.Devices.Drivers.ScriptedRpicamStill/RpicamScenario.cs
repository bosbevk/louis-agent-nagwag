using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.ScriptedRpicamStill;

/// <summary>
/// What the stand-in does once started, named by the test in an environment variable: a still, a failure, nothing,
/// too much, junk, a hang, a flood of errors, or a camera another process holds.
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

    /// <summary>Writes nothing and sleeps until it is killed.</summary>
    [WireName("hang")] Hang,

    /// <summary>Writes far more errors than a pipe holds, then a whole JPEG, and exits cleanly.</summary>
    [WireName("stderr_flood")] StderrFlood,

    /// <summary>Fails as the utility does when another process holds the camera, and exits 255.</summary>
    [WireName("camera_held")] CameraHeld
}
