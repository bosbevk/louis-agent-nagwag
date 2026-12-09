namespace Nagwag.Devices.Service.Lights;

/// <summary>Where the lights keep their protection history, from the device's settings.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record LightsOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Lights";

    /// <summary>
    /// The folder of the lights' history. Empty, the default, names none: the lights stay unavailable and no history
    /// is made, and the camera still starts.
    /// </summary>
    public string HistoryFolder { get; init; } = "";
}
