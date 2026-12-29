using System.Globalization;
using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Movements.Waking.Calming;

/// <summary>
/// Finds the words of an AI that calm the person down, and takes them out while something is open. Only a part that
/// says nothing else is cut from its sentence. In any doubt the whole sentence goes, and whoever asked hears that it
/// may have held news.
/// </summary>
internal static partial class CalmWords
{
    /// <summary>These words without what calms in them.</summary>
    public static CalmCut TakeOut(string answer)
    {
        if (!Calming().IsMatch(Straighten(answer))) return new CalmCut(answer, WasCut: false, MayHaveLostNews: false);

        var kept = Sentence().Matches(answer).Select(sentence => CutOne(sentence.Value)).ToList();
        return new CalmCut(string.Concat(kept.Select(one => one.Said)).Trim(), kept.Exists(one => one.WasCut),
            kept.Exists(one => one.MayHaveLostNews));
    }

    /// <summary>Whether these words tell the person to get up, and not that they needn't.</summary>
    public static bool TellToGetUp(string answer) => GetUp().IsMatch(Straighten(answer));

    /// <summary>One sentence, with the space after it.</summary>
    private static CalmCut CutOne(string sentence)
    {
        if (!Calming().IsMatch(Straighten(sentence)))
            return new CalmCut(sentence, WasCut: false, MayHaveLostNews: false);

        var parts = Part().Matches(sentence).Where(part => part.Length > 0).ToList();
        var calming = parts.Where(part => Calming().IsMatch(Straighten(part.Value))).ToList();
        List<Match> others = [.. parts.Except(calming).Where(part => SaysAnything(part.Groups["words"].Value))];
        // Words of news in one part with the calming ones can't be told from them. What only says that something isn't
        // there calms as well, and may be that somebody is gone.
        var isClean = calming.TrueForAll(part => !SaysAnything(Calming().Replace(Straighten(part.Value), " ")));
        if (others.Count == 0 && isClean) return new CalmCut("", WasCut: true, MayHaveLostNews: false);
        if (!isClean || others.TrueForAll(part => Missing().IsMatch(Straighten(part.Value))))
        {
            // Nothing may ever take away that they are to get up.
            return TellToGetUp(sentence)
                ? new CalmCut(sentence, WasCut: false, MayHaveLostNews: false)
                : new CalmCut("", WasCut: true, MayHaveLostNews: true);
        }

        var kept = parts.Except(calming).ToList();
        var first = kept[0] == parts[0] ? kept[0].Value : kept[0].Groups["words"].Value;
        var words = (first + string.Concat(kept.Skip(1).Select(part => part.Value))).Trim();
        var end = words[^1] is '.' or '!' or '?' or '"' ? "" : ".";
        return new CalmCut($"{char.ToUpper(words[0], CultureInfo.InvariantCulture)}{words[1..]}{end} ", WasCut: true,
            MayHaveLostNews: false);
    }

    /// <summary>Whether there is a word in it beside those that only hold a sentence together.</summary>
    private static bool SaysAnything(string words) => Word().Matches(Straighten(words))
        .Any(word => !Filler.Contains(word.Value.ToLowerInvariant()));

    private static string Straighten(string words) => words.Replace('\u2019', '\'');

    /// <summary>The words that say nothing by themselves beside calming ones.</summary>
    private static readonly HashSet<string> Filler = new(StringComparer.Ordinal)
    {
        "a", "again", "all", "and", "because", "but", "for", "here", "i", "i'd", "is", "it", "it's", "just", "like",
        "looks", "means", "moment", "now", "really", "right", "say", "seems", "since", "so", "still", "that", "that's",
        "the", "then", "there", "there's", "think", "this", "to", "tonight", "which", "yet", "you"
    };

    /// <summary>What calms: that they needn't get up, that nothing needs them, or that all is safe or over.</summary>
    [GeneratedRegex(
        """
        \bno\s+(?:need|reason)\s+(?:for\s+you\s+)?to\s+(?:get\s+up|worry|look)\b
        |\b(?:needn't|need\s+not|don't\s+(?:need|have)\s+to)\s+(?:get\s+up|worry|look)\b
        |\bnothing\s+(?:(?:that|here|there|in\s+it)\s+)*needs?\s+you(?:r\s+\w+)?\b
        |\bnothing\s+to\s+worry\s+about\b
        |\b(?:doesn't|does\s+not|don't|do\s+not)\s+need\s+you\b
        |\byou\s+can\s+(?:safely\s+|just\s+)?(?:stay\s+in\s+bed|relax|go\s+back\s+to\s+(?:sleep|bed))\b
        |(?<!\bnot\s+)\ball\s+clear\b
        |\ball(?:'s|\s+is)\s+well\b
        |\bit(?:'s|\s+is)\s+over\b(?=\s*(?:[.,;!?]|now\b|for\b|$))
        |\b(?:is|are|you're)\s+safe\b(?!\s+to\b)
        """, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Calming();

    /// <summary>That somebody is to get up. What only denies that stands right before it.</summary>
    [GeneratedRegex(
        """
        (?<!\b(?:no\s+(?:need|reason)(?:\s+for\s+you)?\s+to|nothing\s+to|needn't|need\s+not
           |(?:don't|not)\s+(?:need|have)\s+to|don't)\s+)
        \bget\s+up\b
        """, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex GetUp();

    /// <summary>That something or somebody isn't there. That it can't be made out is another thing.</summary>
    [GeneratedRegex(@"\b(?:no|not|none|nothing|nobody|no-one|without|(?!can't\b|couldn't\b)\w+n't)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Missing();

    /// <summary>A sentence with its end and the space after it.</summary>
    [GeneratedRegex(@".+?(?:[.!?]+[""')\u201D]*(?:\s+|$)|$)", RegexOptions.Singleline)]
    private static partial Regex Sentence();

    /// <summary>
    /// A part of a sentence, with the joint before it: a comma, a semicolon, a dash, or a bare "so", "and" or "but".
    /// </summary>
    [GeneratedRegex(
        """
        (?<joint>\s*[,;]\s*(?:(?:so|and|but)\s+)?|\s+[-\u2013\u2014]\s+(?:(?:so|and|but)\s+)?|\s+(?:so|and|but)\s+|)
        (?<words>(?:(?!\s*[,;]|\s+[-\u2013\u2014]\s|\s+(?:so|and|but)\s).)*)
        """, RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Part();

    [GeneratedRegex(@"[\p{L}\p{N}]+(?:'\p{L}+)?")]
    private static partial Regex Word();
}
