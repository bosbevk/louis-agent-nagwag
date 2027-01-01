using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid;

/// <summary>
/// Takes out of an AI's words that hands or a face can't be seen, or what somebody carries. What somebody hides, covers
/// or holds stays, since that is news.
/// </summary>
internal static partial class HandsUnseen
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    private const string Whose = @"(?:(?:the\s+)?(?:man|woman|child|person)(?:\s+\d{1,3})?['’]s|his|her|their|the)";

    private const string Parts =
        $@"{Whose}\s+(?:hands?|face)(?:\s+(?:and|or)\s+(?:(?:his|her|their)\s+)?(?:hands?|face))?";

    private const string Cannot = @"(?:still\s+)?(?:can\s*not|can['’]t|could\s+not|couldn['’]t|do\s+not|don['’]t)";

    private const string They = @"(?:(?:the\s+)?(?:man|woman|child|person)(?:\s+\d{1,3})?|he|she|they)";

    private const string Carry = @"(?:(?:is|are)\s+)?(?:carry|carries|carrying|holds?|holding)";

    private const string When = @"(?:\s+(?:now|yet|clearly|well|here|from\s+here|at\s+the\s+moment))*";

    /// <summary>These words without such parts.</summary>
    public static string TakeOut(string words)
    {
        // "He holds something, but I can't tell what he holds" is one piece of news.
        var left = NewSentences.HoldsSomething.IsMatch(words) ? words : CarriesUnknown.Replace(words, "");
        return Unseen.Replace(left, "");
    }

    /// <summary>"So I can't tell if they carry anything", and not "I can't tell if they are climbing".</summary>
    [GeneratedRegex($$"""
        (?:{{NothingDone.Begins}}|(?<joint>,?\s+so\s+))(?:
            i\s+{{Cannot}}\s+(?:tell|say|see|know|make\s+out)\s+(?:
                (?:if|whether)\s+{{They}}\s+{{Carry}}\s+(?:anything|something) | what\s+{{They}}\s+{{Carry}}) |
            what\s+{{They}}\s+{{Carry}}\s+(?:(?:is|are)\s+(?:still\s+)?(?:not|un)\s*|(?:is|are)n['’]t\s+)
                (?:clear|visible|known|seen))
        (?:\s+in\s+(?:his|her|their)\s+hands?)?{{When}}{{NothingDone.Ends}}{{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex CarriesUnknown { get; }

    /// <summary>"Their hands still can't be seen", and not "their face can't be seen behind a mask".</summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}(?:
            i\s+{{Cannot}}\s+(?:see|make\s+out)\s+{{Parts}} |
            {{Parts}}\s+(?:{{Cannot}}\s+be\s+(?:seen|made\s+out) |
                (?:is|are)\s+(?:still\s+)?not\s+(?:seen|visible|in\s+view|clear) |
                (?:still\s+)?(?:is|are)n['’]t\s+(?:seen|visible|in\s+view|clear)))
        {{When}}{{NothingDone.Ends}}{{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex Unseen { get; }
}
