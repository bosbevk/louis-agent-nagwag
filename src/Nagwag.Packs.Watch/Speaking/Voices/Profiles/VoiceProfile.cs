namespace Nagwag.Packs.Watch.Speaking.Voices.Profiles;

/// <summary>
/// One voice a person can choose: its short name, who makes it, the provider's own name for it, the language it
/// speaks, which speaker in a voice that holds several, and the voice that speaks when this one can't.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public sealed record VoiceProfile(
    string Name,
    VoiceProviderName Provider,
    string Voice,
    SpokenLanguage Language,
    int? Speaker,
    VoiceProfile? StandIn)
{
    private const string MultilingualMark = "Multilingual";

    /// <summary>Whether the voice speaks many languages, so it has to be told which one.</summary>
    public bool IsMultilingual => Voice.Contains(MultilingualMark, StringComparison.Ordinal);

    /// <summary>Whether the voice can speak the language it is listed for, going by the voice's own name.</summary>
    public bool SpeaksItsLanguage => IsMultilingual || StartsWithItsLanguage;

    /// <summary>Whether a voice's name can go into a web address or a file's path as it is.</summary>
    internal static bool IsNamePlain(string? voice) =>
        !string.IsNullOrWhiteSpace(voice) &&
        voice.All(letter => char.IsAsciiLetterOrDigit(letter) || letter is '-' or '_');

    /// <summary>Whether the voice's name starts with its language: Azure writes af-ZA there, and Piper af_ZA.</summary>
    private bool StartsWithItsLanguage =>
        Voice.StartsWith($"{LanguageLetters}-", StringComparison.Ordinal) ||
        Voice.StartsWith($"{LanguageLetters}_", StringComparison.Ordinal);

    /// <summary>The letters a provider starts a voice's name with, for this language.</summary>
    private string LanguageLetters => Language switch
    {
        SpokenLanguage.Afrikaans => "af",
        SpokenLanguage.English => "en",
        _ => throw new ArgumentOutOfRangeException(nameof(Language), Language, null)
    };
}
