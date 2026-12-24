namespace Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

/// <summary>
/// The voices as the settings give them: the list, the one chosen for each language, and how to reach their providers.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record VoiceOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Voice";

    /// <summary>The short name of the voice that speaks Afrikaans.</summary>
    public string Afrikaans { get; init; } = "";

    /// <summary>The short name of the voice that speaks English.</summary>
    public string English { get; init; } = "";

    /// <summary>Every voice a person can choose, by its short name.</summary>
    public Dictionary<string, VoiceProfileOptions> Profiles { get; init; } = [];

    /// <summary>How to reach Azure's voices.</summary>
    public AzureVoiceOptions Azure { get; init; } = new();

    /// <summary>Where Piper and its voices are on this computer.</summary>
    public PiperVoiceOptions Piper { get; init; } = new();
}
