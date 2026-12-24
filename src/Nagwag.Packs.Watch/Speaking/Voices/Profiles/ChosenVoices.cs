using LouisAgent.Choices;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Packs.Watch.Speaking.Voices.Profiles;

/// <summary>The voice a person chose for each language, with its stand-in. The AI has no way to change it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0021-speech-is-made-on-the-main-computer.md">decision record 0021: speech is made on the main computer and sent as finished sound</seealso>
public sealed class ChosenVoices
{
    private readonly Dictionary<SpokenLanguage, VoiceProfile> _chosen;

    private ChosenVoices(Dictionary<SpokenLanguage, VoiceProfile> chosen) => _chosen = chosen;

    /// <summary>The choice the settings make. They must have passed their check first.</summary>
    public static ChosenVoices From(VoiceOptions options)
    {
        // Each voice is kept with its name, since a person may choose it in other capitals than the list's.
        var listed = options.Profiles.ToDictionary(voice => voice.Key, StringComparer.OrdinalIgnoreCase);

        var chosen = new Dictionary<SpokenLanguage, VoiceProfile>
        {
            [SpokenLanguage.Afrikaans] = Find(options.Afrikaans, listed),
            [SpokenLanguage.English] = Find(options.English, listed)
        };
        return new ChosenVoices(chosen);
    }

    /// <summary>The voice that speaks this language.</summary>
    public VoiceProfile Of(SpokenLanguage language) => _chosen[language];

    /// <summary>The voice with this name, its stand-in with it. A stand-in has none of its own.</summary>
    private static VoiceProfile Find(string name, Dictionary<string, KeyValuePair<string, VoiceProfileOptions>> listed)
    {
        // A name that isn't listed is never repeated, since a key may have been pasted there.
        if (!listed.TryGetValue(name, out var voice)) throw new ArgumentException(null, nameof(name));

        var profile = Read(voice.Key, voice.Value);
        if (string.IsNullOrWhiteSpace(voice.Value.StandIn)) return profile;
        if (!listed.TryGetValue(voice.Value.StandIn, out var standIn))
            throw new ArgumentException(null, nameof(listed));

        return profile with { StandIn = Read(standIn.Key, standIn.Value) };
    }

    /// <summary>One voice on the list, without its stand-in. What can't be read is refused, not guessed.</summary>
    private static VoiceProfile Read(string name, VoiceProfileOptions settings)
    {
        // A setting that is blank reads as no choice rather than a wrong one, so it is the choice that is looked at.
        SettingChoice.TryParse<VoiceProviderName>(settings.Provider, out var provider);
        SettingChoice.TryParse<SpokenLanguage>(settings.Language, out var language);
        if (provider is null || language is null || !settings.TryReadSpeaker(out var speaker))
            throw new ArgumentException(null, nameof(settings));

        // A null in a settings file arrives as one, over the setting's own default.
        return new VoiceProfile(name, provider.Value, settings.Voice ?? "", language.Value, speaker, StandIn: null);
    }
}
