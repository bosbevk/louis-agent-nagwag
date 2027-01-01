using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Plainer;

/// <summary>
/// Takes out of an AI's words that man 2 is a man, which his name says. What he does beside it stays, and so does that
/// person 3 is a man, since that is news.
/// </summary>
internal static partial class SelfSaid
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    private const string IsThat = """
        \b(?<who>(?<word>man|woman|child|person)\s+\d{1,3})\s+
        (?:(?:seems|appears|looks)\s+to\s+be|is|may\s+be|might\s+be)\s+(?:an?\s+(?:\k<word>|person)|somebody|someone)\b
        """;

    /// <summary>These words without it.</summary>
    public static string TakeOut(string words)
    {
        var told = GoesOn.Replace(Alone.Replace(words, ""),
            said => $"{said.Groups["who"].Value} {(said.Groups["doing"].Success ? "is " : "")}");
        return told.Trim();
    }

    /// <summary>"Man 2 seems to be a man.", and not "man 2 seems to be a man in a cap".</summary>
    [GeneratedRegex($$"""
        (?:(?<=^|[.!?;]\s+)(?<first>)|,?\s+(?:and|but|while)\s+|,\s+){{IsThat}}
        \s*(?(first)(?:[.;!?]\s*|$)|(?=[.,;!?]|$))
        """, Options)]
    private static partial Regex Alone { get; }

    /// <summary>"Man 2 is a man, standing" or "a man who holds", and not "man 2 is a man, and it rains".</summary>
    [GeneratedRegex($$"""
        {{IsThat}}(?:,?\s+(?<doing>(?=[a-z]+ing\b)) | ,?\s+(?:who|that)\s+)
        """, Options)]
    private static partial Regex GoesOn { get; }
}
