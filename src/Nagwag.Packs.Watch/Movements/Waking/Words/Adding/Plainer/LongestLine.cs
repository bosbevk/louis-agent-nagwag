using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Plainer;

/// <summary>
/// Keeps what an AI says of one look as short as its instructions ask, by leaving out whole sentences from the end.
/// The first one stays, and so does every warning.
/// </summary>
internal static partial class LongestLine
{
    /// <summary>The most words of one line, as the Manager agent's instructions have it.</summary>
    private const int MostWords = 50;

    /// <summary>The words "the man in the orange jacket", which the person reads for "man 2".</summary>
    private const int WordsOfAName = 6;

    /// <summary>These words, without the last sentences when they are too many.</summary>
    public static string Cut(string words)
    {
        List<string> kept = [.. Ends.Split(words)];
        while (kept.Sum(Count) > MostWords)
        {
            var last = kept.FindLastIndex(sentence => !IsWarning(sentence));
            if (last <= 0) break;

            kept.RemoveAt(last);
        }

        return string.Join(' ', kept);
    }

    private static int Count(string sentence)
    {
        var names = Name.Count(sentence);
        return Name.Replace(sentence, "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Length +
               (names * WordsOfAName);
    }

    /// <summary>Whether this is a warning, or a call to get up, or may be one.</summary>
    internal static bool IsWarning(string sentence) => BorneOutWords.Warns(sentence) || Alarm.IsMatch(sentence);

    /// <summary>Where a sentence ends.</summary>
    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex Ends { get; }

    /// <summary>"Man 2", and not "the man".</summary>
    [GeneratedRegex(@"\b(?:man|woman|child|person)\s+\d{1,3}\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Name { get; }

    /// <summary>"Get up and look now" or "there is smoke", and not "the man looks up".</summary>
    [GeneratedRegex("""
        \b(?:get\s+up|look\s+now|careful|danger\w*|urgent\w*|fires?|burn\w*|flames?|smoke|hurt|injur\w*|bleed\w*|blood|
             fall(?:s|en|ing)?|fell|collaps\w*|fight\w*|attack\w*|hit(?:s|ting)?|steal\w*|stole|break(?:s|ing)?|
             broke\w*|smash\w*|help|alarm|mask\w*|cover\w*)\b
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex Alarm { get; }
}
