using System.Text.RegularExpressions;

namespace Nagwag.Bench.Cli.ModelView.Claims.Finding;

/// <summary>
/// Finds the sentences that say nothing of the kind was there earlier or is kept, and those that say photos were shown.
/// </summary>
/// <remarks>In doubt a sentence is one: a look-up too many is better than a visitor denied.</remarks>
internal static partial class RecordClaims
{
    /// <summary>Whether this sentence says so, as the answer to this line.</summary>
    public static bool IsIn(string sentence, AskedLine asked)
    {
        var said = sentence.Trim();
        if (said.EndsWith('?') || Myself.IsMatch(said)) return false;
        if (NoRecord.IsMatch(said)) return true;

        // "No small white dog?" has no word of earlier, and still asks what was seen.
        var isOfSeen = asked.IsOfPhotos || asked.IsOfEarlier || asked.Things.Count > 0;
        return (asked.IsOfPhotos && Shown.IsMatch(said)) ||
               (isOfSeen && No.IsMatch(said) && Kept.IsMatch(said));
    }

    [GeneratedRegex(@"\b(?:no|any|not in my|not have a)\s+(?:kept\s+|such\s+)?records?\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NoRecord { get; }

    [GeneratedRegex(@"\b(?:no|not|never|nobody|none|nothing|unable|cannot|\w+n't)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex No { get; }

    [GeneratedRegex(
        @"\b(?:records?|recorded|photos?|pictures?|pics?|images?|events?|see|seen|saw|find|found|was|were|came|come|" +
        @"happened|here|there|any(?:body|one|thing)?|some(?:body|one)|nobody|know|information)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Kept { get; }

    [GeneratedRegex(@"\b(?:here (?:are|is)|shown|showed|opened|on your screen)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Shown { get; }

    /// <summary>"I can't see a picture myself", which is of the AI and not of the record.</summary>
    [GeneratedRegex(@"\bmyself\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Myself { get; }
}
