using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Packs.Watch.Messages.VoiceSettings;
using Nagwag.Packs.Watch.Messages.VoiceSettings.Holes;

namespace Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

/// <summary>
/// Checks the voices' settings as a program starts, and names every setting that is wrong. It never repeats what a
/// setting holds, since somebody may have pasted a key there.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0021-speech-is-made-on-the-main-computer.md">decision record 0021: speech is made on the main computer and sent as finished sound</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class VoiceOptionsValidator(Func<PiperVoiceOptions, string, InstalledVoice?> findInstalled)
    : IValidateOptions<VoiceOptions>
{
    // Azure's own longest name for a region has 18, so this leaves room for a longer one and stops a longer text.
    private const int MostRegionLetters = 24;

    /// <summary>Passes settings that name only voices that can speak, and says why each wrong one is refused.</summary>
    public ValidateOptionsResult Validate(string? name, VoiceOptions options)
    {
        List<string> refusals =
        [
            .. CheckChoice(nameof(VoiceOptions.Afrikaans), options.Afrikaans, SpokenLanguage.Afrikaans, options),
            .. CheckChoice(nameof(VoiceOptions.English), options.English, SpokenLanguage.English, options),
            .. options.Profiles.SelectMany(voice => CheckProfile(voice.Key, voice.Value, options)),
            .. CheckPlaces(options)
        ];

        return refusals.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(refusals);
    }

    /// <summary>What is wrong with the voice chosen for a language.</summary>
    private static IEnumerable<string> CheckChoice(string setting, string chosen, SpokenLanguage language,
        VoiceOptions options)
    {
        if (!options.TryFind(chosen, out var voice))
            yield return Refuse(setting, VoiceSettingsMessage.ChoiceNotAVoice);
        else if (IsAnother(voice.Value.FindLanguage(), language))
            yield return Refuse(setting, VoiceSettingsMessage.ChoiceOfAnotherLanguage);
    }

    /// <summary>What is wrong with one voice on the list, one reason for each setting.</summary>
    private IEnumerable<string> CheckProfile(string name, VoiceProfileOptions profile, VoiceOptions options)
    {
        var provider = profile.FindProvider();
        var language = profile.FindLanguage();
        var section = $"{nameof(VoiceOptions.Profiles)}:{name}";

        if (provider is null)
        {
            var providers = new ProviderUnknownHoles(string.Join(", ", SettingChoice.Names<VoiceProviderName>()));
            yield return Refuse($"{section}:{nameof(profile.Provider)}", VoiceSettingsMessage.ProviderUnknown,
                providers);
        }

        if (language is null)
        {
            var languages = new LanguageUnknownHoles(string.Join(", ", SettingChoice.Names<SpokenLanguage>()));
            yield return Refuse($"{section}:{nameof(profile.Language)}", VoiceSettingsMessage.LanguageUnknown,
                languages);
        }

        // What the other settings must be hangs on who makes the voice.
        if (provider is null) yield break;

        // Only a voice whose own name is right is looked for on this computer.
        var voiceRefusal = FindVoiceRefusal(name, profile, provider.Value, language);
        var installed = voiceRefusal is null && provider is VoiceProviderName.Piper && language is not null
            ? FindInstalled(options.Piper, profile.Voice)
            : null;
        if (installed is not null && installed.SampleRate != SpeechSound.SampleRate)
            voiceRefusal = VoiceSettingsMessage.RateNotOurs;

        if (voiceRefusal is { } wrongVoice)
            yield return Refuse($"{section}:{nameof(profile.Voice)}", wrongVoice);
        if (FindStandInRefusal(profile, provider.Value, language, options) is { } wrongStandIn)
            yield return Refuse($"{section}:{nameof(profile.StandIn)}", wrongStandIn);
        if (FindSpeakerRefusal(profile, provider.Value, installed) is { } wrongSpeaker)
            yield return Refuse($"{section}:{nameof(profile.Speaker)}", wrongSpeaker);
    }

    /// <summary>Why the provider's name for the voice is refused, or none. A pretend voice needs no name.</summary>
    private static VoiceSettingsMessage? FindVoiceRefusal(string name, VoiceProfileOptions profile,
        VoiceProviderName provider, SpokenLanguage? language)
    {
        if (provider is VoiceProviderName.Pretend) return null;
        if (!IsPlain(profile.Voice)) return VoiceSettingsMessage.VoiceNotPlain;
        if (language is null) return null;

        var voice = new VoiceProfile(name, provider, profile.Voice, language.Value, Speaker: null, StandIn: null);
        return voice.SpeaksItsLanguage ? null : VoiceSettingsMessage.VoiceOfAnotherLanguage;
    }

    /// <summary>Why the stand-in is refused, or none. Only an Azure voice has one, and it is a Piper voice.</summary>
    private static VoiceSettingsMessage? FindStandInRefusal(VoiceProfileOptions profile, VoiceProviderName provider,
        SpokenLanguage? language, VoiceOptions options)
    {
        var isSet = !string.IsNullOrWhiteSpace(profile.StandIn);
        if (provider is not VoiceProviderName.Azure) return isSet ? VoiceSettingsMessage.StandInNotWanted : null;
        if (!isSet) return VoiceSettingsMessage.StandInMissing;
        if (!options.TryFind(profile.StandIn, out var standIn)) return VoiceSettingsMessage.StandInUnknown;

        // A stand-in whose own settings can't be read is refused there, and not here a second time.
        if (standIn.Value.FindProvider() is not (null or VoiceProviderName.Piper))
            return VoiceSettingsMessage.StandInNotPiper;
        return IsAnother(standIn.Value.FindLanguage(), language)
            ? VoiceSettingsMessage.StandInOfAnotherLanguage
            : null;
    }

    /// <summary>Why the speaker is refused, or none. Only a Piper voice has one.</summary>
    private static VoiceSettingsMessage? FindSpeakerRefusal(VoiceProfileOptions profile, VoiceProviderName provider,
        InstalledVoice? installed)
    {
        if (provider is not VoiceProviderName.Piper)
            return string.IsNullOrWhiteSpace(profile.Speaker) ? null : VoiceSettingsMessage.SpeakerNotWanted;
        if (!profile.TryReadSpeaker(out var speaker)) return VoiceSettingsMessage.SpeakerNotANumber;

        // Speakers are counted from 0, so nine of them end at 8.
        return speaker >= installed?.Speakers ? VoiceSettingsMessage.SpeakerTooHigh : null;
    }

    /// <summary>What the voice's own file says, or none when it isn't on this computer.</summary>
    private InstalledVoice? FindInstalled(PiperVoiceOptions piper, string voice) =>
        Path.IsPathFullyQualified(piper.VoicesFolder ?? "") ? findInstalled(piper, voice) : null;

    /// <summary>What is wrong with where the providers are.</summary>
    private static IEnumerable<string> CheckPlaces(VoiceOptions options)
    {
        if (!IsRegion(options.Azure.Region))
            yield return Refuse($"{nameof(options.Azure)}:{nameof(options.Azure.Region)}",
                VoiceSettingsMessage.RegionNotPlain);
        if (IsPartOfAPath(options.Piper.Program))
            yield return Refuse($"{nameof(options.Piper)}:{nameof(options.Piper.Program)}",
                VoiceSettingsMessage.PathNotFull);
        if (IsPartOfAPath(options.Piper.VoicesFolder))
            yield return Refuse($"{nameof(options.Piper)}:{nameof(options.Piper.VoicesFolder)}",
                VoiceSettingsMessage.PathNotFull);
    }

    /// <summary>Whether both languages are known and they differ.</summary>
    private static bool IsAnother(SpokenLanguage? language, SpokenLanguage? wanted) =>
        language is not null && wanted is not null && language != wanted;

    /// <summary>Whether a voice's name can go into a web address or a file's path as it is.</summary>
    private static bool IsPlain(string? voice) =>
        !string.IsNullOrWhiteSpace(voice) &&
        voice.All(letter => char.IsAsciiLetterOrDigit(letter) || letter is '-' or '_');

    // The region becomes part of a web address, so a dot, a slash or an accented letter could lead to another host.
    /// <summary>Whether this could be one of Azure's names for a region.</summary>
    private static bool IsRegion(string? region) =>
        !string.IsNullOrWhiteSpace(region) && region.Length <= MostRegionLetters &&
        region.All(char.IsAsciiLetterOrDigit);

    /// <summary>Whether a path is given and it isn't a full one. One left blank only means Piper isn't used.</summary>
    private static bool IsPartOfAPath(string? path) =>
        !string.IsNullOrWhiteSpace(path) && !Path.IsPathFullyQualified(path);

    /// <summary>The words that refuse one setting, by its whole name.</summary>
    private static string Refuse(string setting, VoiceSettingsMessage why, object? holes = null)
    {
        var refused = new RefusedHoles($"{VoiceOptions.Section}:{setting}", MessageText.Format(why, holes));
        return MessageText.Format(VoiceSettingsMessage.Refused, refused);
    }
}
