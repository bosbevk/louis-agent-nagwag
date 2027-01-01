using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid;

/// <summary>
/// Takes out of an AI's words that nobody tries anything, and that a fence or a gate can't be seen now, since a fixed
/// thing goes nowhere. That a person or a vehicle isn't seen any more is news and stays.
/// </summary>
internal static partial class NothingDone
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    /// <summary>A part by itself, or one that is joined to what stands before it.</summary>
    private const string Begins = @"(?:(?<=^|[.!?;]\s+)|(?<joint>,?\s+(?:and|but|while)\s+|,\s+))";

    private const string Ends = @"(?=\s*(?:[,.;!?]|$|\b(?:and|but|while)\b))";

    private const string Fixed = """
        (?:the|an?|any)\s+(?:[a-z-]+\s+){0,2}?
        (?:fence|gate|wall|hedge|door|window|palisade|railing|path|pavement|road)s?
        """;

    /// <summary>These words without such parts.</summary>
    public static string TakeOut(string words)
    {
        var told = new[] { NoTry, ShowsNoTry, NotSeen }.Aggregate(words, (left, part) => part.Replace(left, ""));
        // Nothing but the end of a sentence is left where all of it went.
        return Left.Replace(told, "").Trim();
    }

    /// <summary>"They don't seem to be trying anything", and not "they don't seem to move".</summary>
    [GeneratedRegex($$"""
        {{Begins}}(?:(?:man|woman|child|person)\s+\d{1,3}|somebody|nobody|no\s+one|he|she|they)\s+
        (?:(?:(?:do|does|did|is|are|was|were)\s+not|(?:do|does|did|is|are|was|were)n['’]t)\s+
           (?:(?:seem|appear|look)(?:ing)?\s+(?:to\s+be\s+|like\s+(?:he|she|they)(?:\s+is|\s+are|'s|'re)\s+)?)?
           (?:trying|doing|attempting|up\s+to)(?:\s+to\s+do)?\s+any(?:thing|\s+of\s+(?:that|these|those)) |
           (?:is|are|seems?\s+to\s+be|appears?\s+to\s+be)\s+trying\s+(?:nothing|anything))
        (?:\s+(?:now|here|there|else|unusual|suspicious|with\s+(?:it|them)))*{{Ends}}
        """, Options)]
    private static partial Regex NoTry { get; }

    /// <summary>"Nothing shows them trying the gate", and not "nothing stands at the gate".</summary>
    [GeneratedRegex($$"""
        {{Begins}}(?:there\s+is\s+)?nothing(?:\s+(?:in|on|at)\s+the\s+\w+|\s+here|\s+there)?\s+
        (?:that\s+)?(?:shows?|showing|suggests?|suggesting|says|indicates?|points\s+to)\b
        [^.;!?]*?\b(?:try|tries|trying|climb|climbs|climbing|break|breaking|force|forcing)\b[^.;!?]*
        """, Options)]
    private static partial Regex ShowsNoTry { get; }

    /// <summary>"I don't see the fence now; it may be hidden", and not "I don't see the van now".</summary>
    [GeneratedRegex($$"""
        {{Begins}}(?:i\s+(?:do\s+not|don['’]t|can\s*not|can['’]t|no\s+longer)\s+see\s+{{Fixed}} |
           {{Fixed}}\s+(?:is|are)(?:\s+not|n['’]t|\s+no\s+longer)\s+(?:seen|visible|in\s+view) |
           {{Fixed}}\s+(?:may|might|could)\s+be\s+hidden)
        (?:\s+(?:now|any\s*more|any\s+longer|here|there))*{{Ends}}
        (?:\s*[,;.]\s+(?:and\s+|but\s+)?(?:it|they)\s+(?:may|might|could|is|are|must|seems?\s+to)\s+(?:just\s+)?
           (?:be\s+)?(?:hidden|blocked|covered|out\s+of\s+(?:view|sight))[^,.;!?]*)?
        """, Options)]
    private static partial Regex NotSeen { get; }

    /// <summary>A full stop with nothing before it, and not the one of "He waits."</summary>
    [GeneratedRegex(@"(?<=^|[.!?;]\s+)\s*[.,;!?]+\s*")]
    private static partial Regex Left { get; }
}
