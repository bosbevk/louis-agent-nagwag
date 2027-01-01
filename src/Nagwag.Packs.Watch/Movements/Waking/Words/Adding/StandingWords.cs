using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding;

/// <summary>
/// Takes out of an AI's words that a gate, a door or a fence stands open, shut, broken or moved, where nothing in the
/// visit bears that out. All else it says in the same sentence stays.
/// </summary>
internal static partial class StandingWords
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    private const string Noun =
        "(?<noun>gate|door|window|fence|garage|shutter|barrier|wall|lock|latch)(?:e?s)?";

    /// <summary>A thing with what stands before it, or "it" for the one named last.</summary>
    private const string Thing = $$"""
        (?:(?:(?:the|an?|its|their|his|her|that|this)\s+)?
           (?:(?!(?:is|are|and|but|that|who|which|with|the|an?|as|while|so|where)\b)[\w-]+\s+){0,3}?{{Noun}} | it)
        """;

    private const string Is = """
        \s+(?:now\s+|still\s+|also\s+)?
        (?:(?:has|have)\s+been|is\s+standing|is|are|was|were|stands?|stood|hangs?|remains?|remained|swings?|
           (?:appears?|seems?|looks?|appeared|seemed|looked)(?:\s+to\s+(?:be|have\s+been)|\s+like\s+it\s+is)?)
        (?:\s+(?:now|still|also|already|clearly|partly|partially|slightly|wide|fully|half|currently|likely|possibly|
                 left|quite|not))*
        \s+(?<state>open(?:ed)?|ajar|closed|shut|locked|unlocked|latched|unlatched|broken|damaged|bent|smashed|moved|
                 displaced)\b
        """;

    /// <summary>What may still belong to it: "open now", "open behind her".</summary>
    private const string Tail = """
        (?:\s+(?:now|too|again|as\s+well))?
        (?:\s+(?:behind|beside|on|in|to)
           (?:\s+(?!(?:and|but|while|as|when|where|so|because|who|which)\b)[\w'-]+){1,5}?)?
        (?=\s*(?:[,.;!?]|$|(?:and|but|while|as|when|where|so|because|near|with)\b))
        """;

    /// <summary>These words without each such part that isn't borne out.</summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="proof">What the visit has to bear them out.</param>
    public static string TakeOut(string words, StandingProof proof)
    {
        var told = new[] { Which, With, Joined, First }.Aggregate(words, (left, part) => part.Replace(left, found =>
            IsBorneOut(found, left, proof) ? found.Value : found.Groups["kept"].Value));
        told = Adjective.Replace(told, found =>
            IsBorneOut(found, told, proof) ? found.Value : $"{FitArticle(found)} ");
        return Starts.Replace(told.Trim(), start => start.Value.ToUpperInvariant());
    }

    private static bool IsBorneOut(Match found, string words, StandingProof proof)
    {
        // A car's door is no part of the place, and nothing here may hide that it stands open.
        if (Cars.IsMatch(found.Value)) return true;

        var thing = found.Groups["noun"] is { Success: true } noun
            ? noun.Value
            : Nouns.Matches(words[..found.Index]).LastOrDefault()?.Groups["noun"].Value;
        // Nobody knows what "it" is when nothing of the place was named, so that stays.
        return thing is null || proof.Holds(thing, found.Groups["state"].Value);
    }

    /// <summary>"An open gate" becomes "a gate", and "an open orange gate" becomes "an orange gate".</summary>
    private static string FitArticle(Match found)
    {
        var article = found.Groups["article"].Value;
        if (char.ToLowerInvariant(article[0]) is not 'a') return article;

        var isVowel = "aeiou".Contains(found.Groups["next"].Value, StringComparison.OrdinalIgnoreCase);
        return isVowel ? $"{article[0]}n" : $"{article[0]}";
    }

    /// <summary>"The gate, which is now open", and not "the gate, which she opens".</summary>
    [GeneratedRegex($@"(?<kept>\b{Noun}),?\s+(?:which|that)(?:{Is}){Tail}", Options)]
    private static partial Regex Which { get; }

    /// <summary>"... with the gate open", and not "... with the gate key".</summary>
    [GeneratedRegex($$"""
        ,?\s+(?:with|leaving)\s+{{Thing}}\s+(?:wide\s+|now\s+|left\s+|still\s+)?
        (?<state>open|ajar|closed|shut|unlocked|broken|damaged)\b{{Tail}}
        """, Options)]
    private static partial Regex With { get; }

    /// <summary>"..., and the gate appears to be open", and not "..., and she is at the gate".</summary>
    [GeneratedRegex($@"(?:,?\s+(?:and|but|while|so|as|where)\s+|;\s+|,\s+){Thing}{Is}{Tail}", Options)]
    private static partial Regex Joined { get; }

    /// <summary>"The gate is open and ..." at the beginning of a sentence, and not "She is at the gate".</summary>
    [GeneratedRegex($$"""
        (?<=^|[.!?]\s+)
        (?:now,?\s+|i\s+see\s+(?:that\s+)?|it\s+(?:seems|appears|looks\s+like)\s+(?:that\s+)?)?
        {{Thing}}{{Is}}{{Tail}}
        (?:,?\s+(?:and|but|while|as|so|when|where|because)\s+|[,;]\s+|\s*[.!?]+\s*|$)
        """, Options)]
    private static partial Regex First { get; }

    /// <summary>"The open gate", and not "she opened the gate".</summary>
    [GeneratedRegex($$"""
        \b(?<article>the|an?|its|this|that)\s+(?:wide\s+|half\s+|partly\s+|now\s+)?
        (?<state>open|closed|shut|locked|unlocked|broken|damaged)\s+
        (?=(?<next>\w))(?=(?:(?!(?:and|or|but)\b)[\w-]+\s+){0,2}?{{Noun}}\b)
        """, Options)]
    private static partial Regex Adjective { get; }

    /// <summary>"The van's door", and not "the vane".</summary>
    [GeneratedRegex(@"\b(?:car|van|truck|lorry|bakkie|vehicle|boot|bonnet|trailer)(?:'?s)?\b", Options)]
    private static partial Regex Cars { get; }

    /// <summary>"Gate", and not "investigate".</summary>
    [GeneratedRegex($@"\b{Noun}\b", Options)]
    private static partial Regex Nouns { get; }

    /// <summary>The first letter of a sentence when it is a small one, and no other letter.</summary>
    [GeneratedRegex(@"(?:^|(?<=[.!?]\s+))\p{Ll}", RegexOptions.CultureInvariant)]
    private static partial Regex Starts { get; }
}
