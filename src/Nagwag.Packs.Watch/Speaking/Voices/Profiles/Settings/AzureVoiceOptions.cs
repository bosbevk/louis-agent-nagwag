namespace Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

/// <summary>Which of Azure's regions makes the sound, and the key it wants.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0021-speech-is-made-on-the-main-computer.md">decision record 0021: speech is made on the main computer and sent as finished sound</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class AzureVoiceOptions
{
    // A class and not a record like its neighbours: a record writes out all its values as its own text, the key too.

    // Azure's own longest name for a region has 18, so this leaves room for a longer one and stops a longer text.
    private const int MostRegionLetters = 24;

    // From the one to the other stands every letter, digit and mark of plain ASCII, and no space.
    private const char FirstOfAKey = '!';
    private const char LastOfAKey = '~';

    /// <summary>Azure's own name for the region, which is no secret.</summary>
    public string Region { get; init; } = "southafricanorth";

    /// <summary>The key to Azure's speech service, kept in a person's own secrets, never in a file here.</summary>
    public string SpeechKey { get; init; } = "";

    /// <summary>Whether the region could be one of Azure's names for one.</summary>
    internal bool IsRegionPlain =>
        // The region becomes part of a web address, so a dot, a slash or an accented letter could lead to another host.
        !string.IsNullOrWhiteSpace(Region) && Region.Length <= MostRegionLetters &&
        Region.All(char.IsAsciiLetterOrDigit);

    /// <summary>Whether the key can be sent as it is. One left blank only means Azure isn't used.</summary>
    internal bool IsKeyPlain =>
        // The key becomes a line of the request, so a line break in it would start a line of its own there.
        string.IsNullOrWhiteSpace(SpeechKey) ||
        SpeechKey.All(letter => letter is >= FirstOfAKey and <= LastOfAKey);
}
