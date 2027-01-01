using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid;

/// <summary>
/// Takes out of an AI's words that a fence, a gate or another fixed thing can be seen, since it is always there. What
/// else is said of it stays, and what this leaves of a sentence is for <see cref="NothingDone" /> to tidy.
/// </summary>
internal static partial class StandsThere
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    /// <summary>One with what it is like, but not with how it stands: an open gate may be news.</summary>
    private const string Fixed = """
        (?:the|an?)\s+
        (?:(?!(?:open|closed|shut|locked|unlocked|broken|damaged|bent|new|burning|fallen)\b)[a-z-]+\s+){0,3}?
        (?:fence|gate|wall|hedge|door|window|palisade|railing|path|pavement|road|bridge|tree|building)s?\b
        """;

    private const string Often = @"(?:\s+(?:now|still|also|again|clearly|just))*";

    private const string Seen = @"(?:visible|seen|in\s+view|there)";

    /// <summary>Where it is, which makes it no news either.</summary>
    private const string Where = """
        (?:\s+(?:now|here|there|again|too|(?:on|to|in|at)\s+the\s+(?:far\s+)?
           (?:left|right|middle|cent(?:re|er)|back(?:ground)?|front|foreground|distance)))*
        """;

    /// <summary>These words without such parts.</summary>
    public static string TakeOut(string words) =>
        new[] { There, ISee }.Aggregate(SeenAnd.Replace(words, "${thing} "), (left, part) => part.Replace(left, ""));

    /// <summary>"The gate is visible and looks open", and not "the gate is visible and a man waits".</summary>
    [GeneratedRegex($$"""
        (?<thing>\b{{Fixed}})\s+(?:is|are){{Often}}\s+{{Seen}}{{Where}},?\s+and\s+
        (?=(?:is|are|has|have|looks?|seems?|appears?|stands?)\b)
        """, Options)]
    private static partial Regex SeenAnd { get; }

    /// <summary>"A fence is now visible on the left", and not "a fence is visible through the smoke".</summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}{{Fixed}}\s+(?:(?:is|are){{Often}}|can{{Often}}\s+be)\s+{{Seen}}
        {{Where}}{{NothingDone.Ends}}{{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex There { get; }

    /// <summary>"I can see a fence" and "There is a fence on the left", and not "I see a fence that burns".</summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}(?:i{{Often}}(?:\s+can{{Often}})?\s+see|there\s+(?:is|are)){{Often}}\s+{{Fixed}}
        {{Where}}{{NothingDone.Ends}}{{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex ISee { get; }
}
