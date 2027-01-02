using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Plainer;

/// <summary>
/// Writes "her" for "them" in a sentence about one woman, and "him" in one about one man. Where it may mean anybody or
/// anything else, the sentence stays as it was written.
/// </summary>
internal static partial class KnownSex
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    /// <summary>These words with such a word wherever it is sure.</summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="people">How many people the look has, since "them" may be two of them.</param>
    public static string Write(string words, int people) =>
        people > 1 ? words : string.Concat(Ends.Split(words).Select(WriteOne));

    private static string WriteOne(string sentence)
    {
        var named = Named.Matches(sentence).Select(one => one.Value.ToLowerInvariant()).Distinct().ToList();
        if (named.Count != 1 || SomebodyElse.IsMatch(sentence) || Several.IsMatch(sentence)) return sentence;

        var isWoman = named[0].StartsWith("woman", StringComparison.Ordinal);
        var written = They.Replace(sentence, said => Fit(said, isWoman));
        // With any other verb "they walk" would need another ending too.
        return LeftOver.IsMatch(written) ? sentence : written;
    }

    private static string Fit(Match said, bool isWoman)
    {
        var (subject, other, own) = isWoman ? ("she", "her", "her") : ("he", "him", "his");
        var verb = said.Groups["verb"].Value.ToLowerInvariant();
        var word = said.Groups["word"].Value.ToLowerInvariant() switch
        {
            "them" => other,
            "their" => own,
            "themselves" or "themself" => $"{other}self",
            _ => $"{subject} {OneOf(verb)}"
        };
        return char.IsUpper(said.Value[0]) ? $"{char.ToUpperInvariant(word[0])}{word[1..]}" : word;
    }

    /// <summary>The verb as it goes with one person.</summary>
    private static string OneOf(string verb) => verb switch
    {
        "are" or "'re" or "’re" => "is",
        "aren't" or "aren’t" => "isn't",
        "were" => "was",
        "weren't" or "weren’t" => "wasn't",
        "have" or "'ve" or "’ve" => "has",
        "haven't" or "haven’t" => "hasn't",
        "do" => "does",
        "don't" or "don’t" => "doesn't",
        "seem" or "appear" or "look" => $"{verb}s",
        _ => verb
    };

    /// <summary>Right after a sentence, with the space that follows it.</summary>
    [GeneratedRegex(@"(?<=[.!?;]\s+)(?=\S)")]
    private static partial Regex Ends { get; }

    /// <summary>"Woman 1", and not "person 1" or "the woman".</summary>
    [GeneratedRegex(@"\b(?:man|woman)\s+\d{1,3}\b", Options)]
    private static partial Regex Named { get; }

    /// <summary>"Person 2" or "a man", and not "man 2".</summary>
    [GeneratedRegex("""
        \b(?:persons?|people|child|children|men|women|m[ae]n(?!\s+\d)|woman(?!\s+\d)|somebody|someone|others?|another|
             both|two|dogs?|cats?|animals?)\b
        """, Options)]
    private static partial Regex SomebodyElse { get; }

    /// <summary>"The white cars", and not "the metal fence, as".</summary>
    [GeneratedRegex("""
        \b(?:the|his|her|their|some|three|four|several|many|those|these)\s+(?:[a-z-]+\s+){0,2}[a-z-]*[^s\W]s\b
        """, Options)]
    private static partial Regex Several { get; }

    /// <summary>"Them", "they are" or "they may", and not "they walk".</summary>
    [GeneratedRegex("""
        \b(?:(?<word>them|their|themselves|themself)\b |
             (?<word>they)(?:(?<verb>['’](?:re|ve))|\s+(?<verb>(?:are|were|have|do)(?:n['’]t)?|seem|appear|look|
                 can|can['’]t|cannot|could|may|might|must|will|would|should|had))\b)
        """, Options)]
    private static partial Regex They { get; }

    /// <summary>"They walk", and not "she walks".</summary>
    [GeneratedRegex(@"\b(?:they|theirs)\b", Options)]
    private static partial Regex LeftOver { get; }
}
