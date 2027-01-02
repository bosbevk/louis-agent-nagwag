using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid;

/// <summary>
/// Takes out of an AI's words that a fence, a street light or another fixed thing stands or can be seen somewhere,
/// since it is always there. What else is said of it stays, and what this leaves of a sentence is for
/// <see cref="NothingDone" /> to tidy.
/// </summary>
internal static partial class StandsThere
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    /// <summary>
    /// One with what it is like, but not with how it stands: an open gate may be news. "The man at the gate" and "the
    /// car door" are none.
    /// </summary>
    private const string Fixed = """
        (?:the|an?)\s+
        (?:(?!(?:open|closed|shut|locked|unlocked|broken|smashed|damaged|bent|new|burning|fallen|missing|flashing|
              at|by|near|in|on|with|of|to|from|behind|beside|along|under|over|and|or|who|that|the|an?|
              car|truck|van|vehicle)\b)[a-z-]+\s+){0,3}?
        (?:(?:fence|gate|wall|hedge|door|window|palisade|railing|path|pavement|road|bridge|tree|building|
              pole|post|pillar|bush|house|garage|roof|street|driveway|yard|sidewalk|lawn|ground|sky)s? |
           (?:street|garden|wall|porch|outside|outdoor|security|flood)[\s-]*(?:light|lamp)s? |
           (?:lamp|light)[\s-]*posts?)\b
        """;

    private const string Things = $@"{Fixed}(?:(?:,\s+|,?\s+and\s+){Fixed})*";

    internal const string Often = @"(?:\s+(?:now|still|also|again|clearly|just))*";

    private const string Seen = @"(?:visible|seen|in\s+view|there|in\s+(?:its\s+)?place)";

    /// <summary>"Of the area" or "in an open yard": all of the place, which says nothing of where in it.</summary>
    internal const string OfThePlace = """
        (?:in|inside|of|across|around)\s+(?:the|an?|your)\s+(?:(?:open|outdoor|outside|dark|whole|empty)\s+)*
        (?:garage|carport|yard|garden|driveway|street|area|place|property|space|field|grounds?|
           parking\s+(?:lot|area))
        """;

    /// <summary>Where it is, which makes it no news either.</summary>
    internal const string Where = $$"""
        (?:\s+(?:now|here|there|again|too|(?:on|to|in|at)\s+the\s+(?:far\s+)?
           (?:left|right|middle|cent(?:re|er)|back(?:ground)?|front|foreground|distance)
              (?:[\s-]+(?:hand\s+)?side)? |
           {{OfThePlace}} |
           (?:near|by|beside|behind|along|at|against|next\s+to|close\s+to|in\s+front\s+of)\s+{{Fixed}}))*
        """;

    /// <summary>
    /// "Is" and "stands", and "are" and "stand" where the sentence begins with it: "a man and a fence are visible" is
    /// about the man too.
    /// </summary>
    private const string Is = "(?:is|(?(joint)(?!)|are))";

    private const string Stands = $"""
        (?:{Is}{Often}\s+(?:standing|located|situated)|stands|(?(joint)(?!)|stand) |
           (?:remains|stays|(?(joint)(?!)|(?:remain|stay))){Often}(?:\s+(?:standing|{Seen}))?)
        """;

    /// <summary>That something isn't there or can't be seen, whoever or whatever it is said of.</summary>
    internal const string GoneWords = """
        (?:is|are)(?:\s+(?:now|also|already|both|all))*\s+(?:gone|missing|out\s+of\s+(?:view|sight)) |
        (?:is|are)(?:\s+not|n['’]t|\s+no\s+longer)(?:\s+(?:now|also|clearly|currently))*\s+
           (?:visible|seen|there|present|in\s+(?:view|sight)) |
        (?:(?:has|have)(?:\s+(?:now|also|already|both|all|since|just))*\s+)?(?:disappeared|vanished|gone)
           (?:\s+from\s+(?:view|sight|the\s+(?:view|scene|photo|picture|area)))? |
        (?:cannot|can\s+not|can['’]t|can\s+no\s+longer)\s+be\s+seen
        """;

    /// <summary>These words without such parts.</summary>
    public static string TakeOut(string words) =>
        new[] { There, ISee, Gone }
            .Aggregate(SeenAnd.Replace(words, "${thing} "), (left, part) => part.Replace(left, ""));

    /// <summary>"The gate is visible and looks open", and not "the gate is visible and a man waits".</summary>
    [GeneratedRegex($$"""
        (?<thing>\b{{Fixed}})\s+(?:is|are){{Often}}\s+{{Seen}}{{Where}},?\s+and\s+
        (?=(?:is|are|has|have|looks?|seems?|appears?|stands?)\b)
        """, Options)]
    private static partial Regex SeenAnd { get; }

    /// <summary>
    /// "A fence is now visible on the left" and "a street light stands there", and not "a fence is visible through the
    /// smoke" or "the gate stands open".
    /// </summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}{{Things}}\s+
        (?:(?:{{Is}}{{Often}}|can{{Often}}\s+be)\s+{{Seen}} | {{Stands}} |
           {{Is}}(?=\s+(?:on|to|in|at)\s))
        {{Where}}{{NothingDone.Ends}}{{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex There { get; }

    /// <summary>
    /// "The gate has also disappeared from view", since a fixed thing goes nowhere, and not "the gate is broken".
    /// </summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}{{Things}}\s+(?:{{GoneWords}})
        {{Where}}{{NothingDone.Ends}}{{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex Gone { get; }

    /// <summary>"I can see a fence" and "There is a fence on the left", and not "I see a fence that burns".</summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}(?:i{{Often}}(?:\s+can{{Often}})?\s+see|there\s+(?:is|are)){{Often}}\s+{{Things}}
        (?:\s+(?:(?:that|which)\s+(?:is|are)\s+)?(?:standing|visible|stands?))?
        {{Where}}{{NothingDone.Ends}}{{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex ISee { get; }
}
