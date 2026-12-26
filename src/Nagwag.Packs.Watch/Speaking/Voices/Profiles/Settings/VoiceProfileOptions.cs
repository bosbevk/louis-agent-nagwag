using System.Globalization;
using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

/// <summary>One voice on the list, as the settings write it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record VoiceProfileOptions
{
    /// <summary>Who makes the sound: azure, piper or pretend.</summary>
    public string Provider { get; init; } = "";

    /// <summary>The provider's own name for the voice, such as en-ZA-LeahNeural.</summary>
    public string Voice { get; init; } = "";

    /// <summary>The language it speaks: afrikaans or english.</summary>
    public string Language { get; init; } = "";

    /// <summary>
    /// Which speaker, in a Piper voice that holds several, counted from 0. It is text, since .NET drops the whole voice
    /// from the list, without a word, when a number can't be read.
    /// </summary>
    public string? Speaker { get; init; }

    /// <summary>The short name of the Piper voice that speaks when this one can't.</summary>
    public string? StandIn { get; init; }

    /// <summary>Who makes the sound, or none when it is blank or no provider we know.</summary>
    public VoiceProviderName? FindProvider()
    {
        // The parser says yes to a blank, with no choice, so here and in FindLanguage only the choice counts.
        SettingChoice.TryParse<VoiceProviderName>(Provider, out var provider);
        return provider;
    }

    /// <summary>The language it speaks, or none when it is blank or no language we know.</summary>
    public SpokenLanguage? FindLanguage()
    {
        SettingChoice.TryParse<SpokenLanguage>(Language, out var language);
        return language;
    }

    /// <summary>Reads the speaker's number, or none when nothing is set. It says no to text that isn't one.</summary>
    public bool TryReadSpeaker(out int? speaker)
    {
        speaker = null;
        if (string.IsNullOrWhiteSpace(Speaker)) return true;
        if (!int.TryParse(Speaker, NumberStyles.None, CultureInfo.InvariantCulture, out var number)) return false;

        speaker = number;
        return true;
    }
}
