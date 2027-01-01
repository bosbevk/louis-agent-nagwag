using System.Text.RegularExpressions;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Naming;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid;

/// <summary>
/// Takes out of an AI's words that somebody isn't seen now, or that nobody saw which way they went, when the person
/// read before this look that they are gone.
/// </summary>
internal static partial class GoneAlready
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    private const string Who = """
        (?:(?<name>(?:man|woman|child|person)\s+\d{1,3}) |
           the\s+(?:(?:first|other|earlier|previous|same)\s+)?(?:man|woman|child|person)
              (?:\s+(?:in|with|wearing|who|from)\s+
                 (?:(?!\b(?:is|are|isn|aren|has|have|may|might|can|cannot|and|but)\b)[^,.;!?])+)? |
           he|she|they)
        """;

    /// <summary>The program writes "somebody" for an id that the scene doesn't show any more.</summary>
    private const string Someone = """
        (?:some(?:body|one)(?:\s+else)?|(?:one|an?|another)\s+(?:man|woman|child|person))
        (?:\s+(?:in|with|wearing|who|from)\s+
           (?:(?!\b(?:is|are|isn|aren|has|have|may|might|can|cannot|and|but)\b)[^,.;!?])+)?
        """;

    /// <summary>That one isn't there now, which "somebody is hidden behind the van" isn't.</summary>
    private const string IsGone = """
        (?:(?:is|are)(?:\s+not|n['’]t|\s+no\s+longer)\s+(?:to\s+be\s+)?
              (?:seen|visible|there|here|present|in\s+(?:view|sight|the\s+(?:view|photo|picture|yard|area))) |
           (?:cannot|can\s+not|can['’]t|can\s+no\s+longer)\s+be\s+seen |
           (?:is|are)\s+(?:now\s+|already\s+)?(?:gone|out\s+of\s+(?:view|sight|the\s+view)) |
           (?:(?:has|have)\s+)?(?:now\s+|just\s+|already\s+|since\s+)*
              (?:gone(?:\s+away)?|left|disappeared|vanished|(?:walked|moved)\s+(?:away|off|out\s+of\s+(?:view|sight)))
              (?:\s+the\s+(?:yard|area|place|scene|view|photo|picture))?)
        """;

    private const string WhichWay = """
        (?:which\s+way|which\s+direction|where)\s+
        (?:(?<name>(?:man|woman|child|person)\s+\d{1,3})|he|she|they)\s+(?:went|left|walked)
        """;

    private const string Away =
        @"(?:hidden|gone|missing|out\s+of\s+(?:view|sight|the\s+view)|not\s+visible|behind\s+[^,.;!?]*)";

    private const string MayBe =
        @"(?:may|might|could|must|seems?\s+to|appears?\s+to)\s+(?:still\s+|just\s+)?(?:be\s+)?";

    /// <summary>These words without such parts.</summary>
    /// <param name="words">The AI's words, with names in place of ids.</param>
    /// <param name="scene">The scene the AI was woken with; none when nobody was.</param>
    /// <param name="names">What everybody in it is called.</param>
    public static string TakeOut(string words, Scene? scene, SceneNames names)
    {
        if (scene is null) return words;

        // Only who left before this look is old news. Those the scene hands over as new have just gone.
        var news = scene.News.Select(one => one.Who).ToHashSet();
        var isNobodyElseAway = !scene.People.Any(one => one.Seen.Presence is ScenePresence.MayBeHidden ||
                                                        (one.Seen.Presence is not ScenePresence.Here &&
                                                         news.Contains(one.Id)));
        var gone = scene.People.Where(one => one.Seen.Presence is ScenePresence.Gone && !news.Contains(one.Id))
            .Select(one => names.FindName(one.Id.Tell())).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (gone.Count == 0) return words;

        var left = NotSeen.Replace(words, part => IsOld(part) ? "" : part.Value);
        return NobodySaw.Replace(left, part => IsOld(part) ? "" : part.Value);

        bool IsOld(Match part) => !BorneOutWords.Warns(part.Value) &&
            (part.Groups["name"] is { Success: true } name ? gone.Contains(name.Value) : isNobodyElseAway);
    }

    /// <summary>
    /// These words without that somebody is gone or that nobody saw which way, once the person read just that. Whoever
    /// is named by a number stays.
    /// </summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="read">What the person read of the same look.</param>
    public static string TakeOutRead(string words, string read)
    {
        var left = GoneRead.IsMatch(read) ? NotSeen.Replace(words, part => IsOfOne(part) ? part.Value : "") : words;
        if (WhichWayRead.IsMatch(read)) left = NobodySaw.Replace(left, "");
        return left == words ? words : NothingDone.TakeOut(left);

        static bool IsOfOne(Match part) => part.Groups["name"].Success || BorneOutWords.Warns(part.Value);
    }

    /// <summary>"They are gone", and not "they went to the left".</summary>
    [GeneratedRegex(@"\b(?:is|are)\s+gone\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex GoneRead { get; }

    /// <summary>"I didn't see which way they went", and not "they went to the left".</summary>
    [GeneratedRegex(@"\bwhich\s+way\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WhichWayRead { get; }

    /// <summary>"I can't tell which way they went", and not "I saw which way they went".</summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}(?:
            (?:nobody|no\s+one)\s+(?:saw|knows|noticed) |
            (?:i|we)\s+(?:still\s+)?(?:can\s*not|can['’]t|could\s+not|couldn['’]t|do\s+not|don['’]t|did\s+not|didn['’]t)
               \s+(?:tell|see|know|say) |
            it\s+(?:is\s+not|isn['’]t|is\s+still\s+not)\s+(?:known|clear))
        \s+{{WhichWay}}{{NothingDone.Ends}}{{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex NobodySaw { get; }

    /// <summary>"Woman 1 isn't seen now, and may be hidden", and not "she is gone, went to the left".</summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}(?:
            i\s+(?:do\s+not|don['’]t|can\s*not|can['’]t|can\s+no\s+longer|no\s+longer)\s+see\s+(?:{{Who}}|{{Someone}})
               (?:\s*,?\s+who\b[^,.;!?]*)? |
            there\s+is\s+no(?:\s+longer\s+any)?\s+sign\s+of\s+(?:{{Who}}|{{Someone}}) |
            {{Someone}}\s+{{IsGone}} |
            {{Who}}\s+(?:{{IsGone}} | (?:is|are)\s+(?:now\s+|still\s+)?{{Away}} | {{MayBe}}{{Away}}))
        (?:\s+(?:now|right\s+now|any\s*more|any\s+longer|here|there|at\s+the\s+moment|in\s+the\s+(?:photo|picture)))*
        {{NothingDone.Ends}}
        (?:\s*[,;]?\s+(?:(?:and|but|so)\s+)?(?:(?:he|she|they)\s+)?(?:is\s+|are\s+|{{MayBe}})
           {{Away}}{{NothingDone.Ends}})?
        (?!\s*,?\s*(?:and\s+)?went\b)
        {{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex NotSeen { get; }
}
