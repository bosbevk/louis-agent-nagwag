namespace Nagwag.Devices.Service.Settings;

/// <summary>
/// Who this device is, from its settings: its id, a plain name such as gate-camera, which every address it hands
/// out carries.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record DeviceOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Device";

    /// <summary>The device's own name, unique among the devices of one place.</summary>
    public string Id { get; init; } = "camera";

    /// <summary>
    /// The siren's board's own id for the area this camera watches, never a display name. It has no default: a camera
    /// whose settings name none doesn't start.
    /// </summary>
    public string Area { get; init; } = string.Empty;

    /// <summary>
    /// The time zone the camera hangs in, by its IANA name, for the time told on a photo's strip. An empty one or
    /// one this computer doesn't know costs the photos their strip, never the start.
    /// </summary>
    public string TimeZone { get; init; } = "Africa/Johannesburg";
}
