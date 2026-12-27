namespace Nagwag.Devices.Drivers.Camera.Heat.Hardware;

/// <summary>Whether the camera has its power, as far as anybody can tell.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum CameraPowerStatus
{
    // First, so a status nobody set is this one.
    /// <summary>Nobody can tell. The camera may be on and getting warm, so this never counts as off.</summary>
    NotKnown,

    /// <summary>It has its power.</summary>
    On,

    /// <summary>Its power is off, so it makes no heat of its own.</summary>
    Off
}
