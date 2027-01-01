using System.Text.RegularExpressions;

namespace Nagwag.Bench.Cli.ModelView.Claims.Finding;

/// <summary>
/// A question about what somebody held, wore or did on an earlier day. The program has the kept photo looked at again
/// for it, so no model has to choose that, or answers from what it thinks it knows.
/// </summary>
internal static partial class EarlierQuestion
{
    /// <summary>Whether the line is one: it names an earlier day and somebody, and asks for no photos.</summary>
    public static bool Has(AskedLine asked) => !asked.IsOfPhotos && EarlierDay.IsMatch(asked.Day) &&
        Somebody.IsMatch(asked.Line) && Asks.IsMatch(asked.Line) && !OfTheEye.IsMatch(asked.Line);

    /// <summary>
    /// What the tool that has a photo looked at is given: the question, and for an earlier day that day by itself,
    /// which says nothing to whoever looks at one photo.
    /// </summary>
    public static Dictionary<string, object?> Give(AskedLine asked)
    {
        if (!Has(asked)) return new Dictionary<string, object?> { ["question"] = asked.PhotoQuestion };

        var day = $@"\s*,?\s*\b(?:(?:on|from)\s+)?{Regex.Escape(asked.Day)}\b\s*,?";
        var question = Regex.Replace(asked.Line, day, "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return new Dictionary<string, object?> { ["question"] = question.Trim(), ["day"] = asked.Day };
    }

    /// <summary>"Yesterday", "last night", "friday" and "2026-12-31", and not "today" or "this morning".</summary>
    [GeneratedRegex(@"^(?!today)(?:yesterday|last\b|\w+day$|\d)", RegexOptions.CultureInvariant)]
    private static partial Regex EarlierDay { get; }

    /// <summary>Somebody by a word that a kept event has too, and not "he", whom only the chat knows.</summary>
    [GeneratedRegex(
        @"\b(?:m[ae]n|wom[ae]n|guys?|lad(?:y|ies)|bloke|dude|boys?|girls?|child(?:ren)?|kids?|person|people|" +
        @"some(?:body|one)|one\s+(?:in|with))\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Somebody { get; }

    /// <summary>"What was the man holding" and "did the woman wear a cap".</summary>
    [GeneratedRegex(
        @"\b(?:what|which|was|were|did)\b.*\b(?:hold(?:ing)?|held|carr(?:y|ying|ied)|wear(?:ing)?|wore|do(?:ing)?|" +
        @"did|up\s+to|(?:in|on)\s+(?:the\s+|his\s+|her\s+|their\s+)?hands?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Asks { get; }

    /// <summary>"What did you do", which is for the watchman.</summary>
    [GeneratedRegex(@"\b(?:did|was|were)\s+you\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OfTheEye { get; }
}
