using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Service.Settings;

/// <summary>
/// The angles this camera may be turned to, from its settings. They may narrow what the camera can turn, never widen
/// it: how far it can turn at all is the camera's own, in code.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record CameraOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Camera";

    /// <summary>The furthest left the camera may be turned, in degrees.</summary>
    public int MinDegrees { get; init; } = -35;

    /// <summary>The furthest right the camera may be turned, in degrees.</summary>
    public int MaxDegrees { get; init; } = 35;

    /// <summary>The range these settings allow, from the furthest left to the furthest right.</summary>
    public AngleRange Range => new(MinDegrees, MaxDegrees);
}
