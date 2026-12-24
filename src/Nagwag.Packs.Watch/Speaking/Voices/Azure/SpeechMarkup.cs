using System.Xml.Linq;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;

namespace Nagwag.Packs.Watch.Speaking.Voices.Azure;

/// <summary>One sentence in the markup Azure reads: which voice says it, in which language, and the words.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0021-speech-is-made-on-the-main-computer.md">decision record 0021: speech is made on the main computer and sent as finished sound</seealso>
internal static class SpeechMarkup
{
    /// <summary>What stands between the parts of a voice's name: its language, its country and its own name.</summary>
    private const char BetweenParts = '-';

    /// <summary>How many parts say the language: the language itself and its country.</summary>
    private const int LanguageParts = 2;

    private static readonly XNamespace Speech = "http://www.w3.org/2001/10/synthesis";

    /// <summary>
    /// These words, to be said by this voice. They arrive as they were written, also when they look like markup.
    /// </summary>
    public static string For(VoiceProfile profile, string words)
    {
        var language = new XAttribute(XNamespace.Xml + "lang", LanguageOf(profile));

        // A voice of one language needs nothing more. One that speaks many is told which at the words too.
        XNode said = profile.IsMultilingual
            ? new XElement(Speech + "lang", language, words)
            : new XText(words);

        var voice = new XElement(Speech + "voice", new XAttribute("name", profile.Voice), said);
        var speak = new XElement(Speech + "speak",
            new XAttribute("version", "1.0"),
            new XAttribute("xmlns", Speech.NamespaceName),
            language,
            voice);

        // Laid out over lines, the spaces would become part of what is said.
        return speak.ToString(SaveOptions.DisableFormatting);
    }

    /// <summary>The language and country to speak in: South Africa's for a voice that speaks many.</summary>
    private static string LanguageOf(VoiceProfile profile)
    {
        // A name with fewer parts gives what it has, and Azure then says no.
        if (!profile.IsMultilingual)
            return string.Join(BetweenParts, profile.Voice.Split(BetweenParts).Take(LanguageParts));

        return profile.Language switch
        {
            SpokenLanguage.Afrikaans => "af-ZA",
            SpokenLanguage.English => "en-ZA",
            _ => throw new ArgumentOutOfRangeException(nameof(profile), profile.Language, null)
        };
    }
}
