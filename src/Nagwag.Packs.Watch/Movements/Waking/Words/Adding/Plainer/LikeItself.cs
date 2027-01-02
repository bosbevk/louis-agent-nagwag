using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Plainer;

/// <summary>
/// Takes out of an AI's words that something looks like what it was just called, as in "the white van, which looks like
/// a white van" or "the dark van, a dark van". A likeness to anything else, or to somebody of before, stays.
/// </summary>
internal static partial class LikeItself
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    /// <summary>What it is called, as "man 1" or "the man in the red coat", with its last words.</summary>
    private const string Name = """
        (?<name>\b(?<head>[a-z-]+)(?:\s+\d{1,3}|\s+in\s+[^,.;!?]*?\b(?<end>[a-z-]+))?)
        """;

    /// <summary>The same called by that once more, and nothing beside it.</summary>
    private const string Again = """
        \s+(?:also\s+)?looks?\s+like\s+an?\s+(?:[a-z-]+\s+){0,4}?\k<head>
        (?:\s+in\s+[^,.;!?]*?\b\k<end>)?
        """;

    /// <summary>These words without such parts.</summary>
    public static string TakeOut(string words) =>
        Whole.Replace(Twice.Replace(Beside.Replace(words, "${name}"), "${name} "), "").Trim();

    /// <summary>"The dark van, a dark van, drives away", and not "a red van, a white van, and a man".</summary>
    [GeneratedRegex(
        $@"{Name},\s+(?:the|an?)\s+(?:[a-z-]+\s+){{0,3}}?\k<head>,\s+(?!(?:and|or|but|the|an?|one|two)\b)", Options)]
    private static partial Regex Twice { get; }

    /// <summary>"The van, which looks like a van, drives away", and not "the man, who looks like a guard".</summary>
    [GeneratedRegex($@"{Name},\s+(?:which|who|that){Again}(?:,(?=\s)|(?=\s*[.;!?]|$))", Options)]
    private static partial Regex Beside { get; }

    /// <summary>"The van looks like a white van."</summary>
    [GeneratedRegex($@"(?<=^|[.!?]\s+)(?:the|an?)\s+(?:[a-z-]+\s+){{0,4}}?{Name}{Again}[.!]\s*", Options)]
    private static partial Regex Whole { get; }
}
