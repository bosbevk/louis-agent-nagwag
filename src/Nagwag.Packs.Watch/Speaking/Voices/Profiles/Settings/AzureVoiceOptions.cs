namespace Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

/// <summary>Which of Azure's regions makes the sound, and the key it wants.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0021-speech-is-made-on-the-main-computer.md">decision record 0021: speech is made on the main computer and sent as finished sound</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class AzureVoiceOptions
{
    // A class and not a record like its neighbours: a record writes out all its values as its own text, the key too.

    /// <summary>Azure's own name for the region, which is no secret.</summary>
    public string Region { get; init; } = "southafricanorth";

    /// <summary>The key to Azure's speech service, kept in a person's own secrets, never in a file here.</summary>
    public string SpeechKey { get; init; } = "";
}
