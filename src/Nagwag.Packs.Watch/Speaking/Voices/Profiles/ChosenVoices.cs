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
        var chosen = new Dictionary<SpokenLanguage, VoiceProfile>
        {
            [SpokenLanguage.Afrikaans] = Find(options.Afrikaans, options),
            [SpokenLanguage.English] = Find(options.English, options)
        };
        return new ChosenVoices(chosen);
    }

    /// <summary>The voice that speaks this language.</summary>
    public VoiceProfile Of(SpokenLanguage language) => _chosen[language];

    /// <summary>The voice with this name, its stand-in with it. A stand-in has none of its own.</summary>
    private static VoiceProfile Find(string name, VoiceOptions options)
    {
        // A name that isn't listed is never repeated, since a key may have been pasted there.
        if (!options.TryFind(name, out var voice)) throw new ArgumentException(null, nameof(name));

        var profile = Read(voice.Key, voice.Value);
        if (string.IsNullOrWhiteSpace(voice.Value.StandIn)) return profile;
        if (!options.TryFind(voice.Value.StandIn, out var standIn)) throw new ArgumentException(null, nameof(options));

        return profile with { StandIn = Read(standIn.Key, standIn.Value) };
    }

    /// <summary>One voice on the list, without its stand-in. What can't be read is refused, not guessed.</summary>
    private static VoiceProfile Read(string name, VoiceProfileOptions settings)
    {
        if (settings.FindProvider() is not { } provider || settings.FindLanguage() is not { } language ||
            !settings.TryReadSpeaker(out var speaker))
            throw new ArgumentException(null, nameof(settings));

        // A null in a settings file arrives as one, over the setting's own default.
        return new VoiceProfile(name, provider, settings.Voice ?? "", language, speaker, StandIn: null);
    }
}
