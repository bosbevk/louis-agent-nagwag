namespace Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

/// <summary>Where Piper and its voices are on this computer. Both are blank where Piper isn't installed.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record PiperVoiceOptions
{
    /// <summary>The full path of the Python that has Piper in it.</summary>
    public string Program { get; init; } = "";

    /// <summary>The full path of the folder the voices were downloaded to.</summary>
    public string VoicesFolder { get; init; } = "";
}
