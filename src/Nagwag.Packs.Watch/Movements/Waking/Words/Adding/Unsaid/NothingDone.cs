using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid;

/// <summary>
/// Takes out of an AI's words that nobody tries anything, that nothing needs the person, and that a fence or a gate
/// can't be seen now, since a fixed thing goes nowhere. That a person or a vehicle isn't seen any more stays here.
/// </summary>
internal static partial class NothingDone
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    /// <summary>A part by itself, or one that is joined to what stands before it.</summary>
    internal const string Begins = @"(?:(?<=^|[.!?;]\s+)|(?<joint>,?\s+(?:and|but|while)\s+|,\s+))";

    /// <summary>Where such a part ends.</summary>
    internal const string Ends = @"(?=\s*(?:[,.;!?]|$|\b(?:and|but|while)\b))";

    /// <summary>The "and" behind a part that began the sentence, since what follows begins it now.</summary>
    internal const string GoesOn = @"(?(joint)|(?:,?\s+(?:and|but|while)\s+)?)";

    /// <summary>"; it may be hidden", behind that it can't be seen.</summary>
    internal const string ItMayBeHidden = """
        (?:(?:\s*[,;.]\s+(?:and\s+|but\s+)?(?:it|they)|\s*,?\s+(?:and|but)(?:\s+(?:it|they))?)
           \s+(?:may|might|could|is|are|must|seems?\s+to)\s+(?:just\s+)?
           (?:be\s+)?(?:hidden|blocked|covered|out\s+of\s+(?:view|sight))[^,.;!?]*)?
        """;

    private const string Fixed = """
        (?:the|an?|any)\s+(?:[a-z-]+\s+){0,2}?
        (?:fence|gate|wall|hedge|door|window|palisade|railing|path|pavement|road)s?
        """;

    /// <summary>These words without such parts.</summary>
    public static string TakeOut(string words)
    {
        var told = new[] { NoTry, NotDoing, ShowsNoTry, NotSeen, NoNeed }
            .Aggregate(words, (left, part) => part.Replace(left, ""));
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

    /// <summary>
    /// "They are not seen trying the fence", and not "they are not trying the gate any more" or "he is not moving".
    /// </summary>
    [GeneratedRegex($$"""
        {{Begins}}(?:(?:man|woman|child|person)\s+\d{1,3}|somebody|nobody|no\s+one|he|she|they|
           the\s+(?:man|woman|child|person|one)(?:\s+in\s+[^,.;!?]*?)?)\s+
        (?:(?:(?:is|are|was|were)(?:\s+not|n['’]t)|(?:has|have)(?:\s+not|n['’]t)\s+been)
              (?:\s+(?:yet|currently|visibly|clearly|actively|seen|shown|noticed|to\s+be))*\s+
              (?:trying|attempting|doing|climbing|opening|touching|entering|forcing|breaking|interacting) |
           (?:does|do|did)(?:\s+not|n['’]t)\s+(?:try|attempt|climb|open|touch|enter|force|break|interact))\b
        (?:(?!\bany\s*more\b|\bany\s+longer\b|\b(?:and|but|while)\b)[^,.;!?])*{{Ends}}
        (?!\s*,?\s*but\b)
        """, Options)]
    private static partial Regex NotDoing { get; }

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
        {{ItMayBeHidden}}
        """, Options)]
    private static partial Regex NotSeen { get; }

    /// <summary>"Nothing seems to need you right now", and not "nothing needs you except man 1".</summary>
    [GeneratedRegex($$"""
        {{Begins}}(?![^.;!?]*\b(?:except|unless|besides|other\s+than|apart\s+from)\b)(?:
            (?:there\s+is\s+|there['’]s\s+)?(?:nothing|nobody|no\s+one)
                (?:\s+(?:here|there|else|new|now|in\s+the\s+\w+|at\s+the\s+moment))*\s+(?:that\s+)?
                (?:(?:seems?|appears?|looks?)\s+(?:like\s+it\s+|to\s+)?)?
                (?:needs?|requires?|calls?\s+for|asks?\s+for)\s+
                (?:you\b|your\b|to\s+be\s+done\b|
                   (?:any\s+|immediate\s+|urgent\s+|further\s+)*(?:attention|action|doing)\b) |
            (?:there\s+(?:is|seems\s+to\s+be)\s+|there['’]s\s+)?(?:nothing|no\s+(?:need|reason|cause))\s+
                (?:for\s+you\s+)?(?:to\s+(?:worry|do|act|get\s+up|look|check|be)|for\s+(?:worry|alarm|concern))\b |
            you\s+(?:do\s+not|don['’]t)\s+(?:need|have)\s+to\s+(?:worry|do|act|get\s+up|look|check)\b |
            (?:it|this)\s+(?:does\s+not|doesn['’]t)\s+(?:(?:seem|appear)\s+to\s+)?need\s+you(?:r)?\b |
            (?:all|everything|it)\s+(?:is|seems|looks|appears)\s+(?:to\s+be\s+)?(?:all\s+)?(?:quiet|calm)\b |
            (?:all|everything)\s+(?:is|seems|looks|appears)\s+(?:to\s+be\s+)?(?:normal|fine|in\s+order|as\s+before)\b)
        (?:(?!,|\b(?:but|while)\b|\band\b(?!\s+(?:look|check)\b))[^.;!?])*{{Ends}}{{GoesOn}}
        """, Options)]
    private static partial Regex NoNeed { get; }

    /// <summary>A full stop with nothing before it, and not the one of "He waits."</summary>
    [GeneratedRegex(@"(?<=^|[.!?;]\s+)\s*[.,;!?]+\s*")]
    private static partial Regex Left { get; }
}
