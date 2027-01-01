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
           the\s+(?:man|woman|child|person)
              (?:\s+(?:in|with|wearing)\s+
                 (?:(?!\b(?:is|are|isn|aren|has|have|may|might|can|cannot|and|but)\b)[^,.;!?])+)? |
           he|she|they)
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

    /// <summary>These words without that nobody saw which way somebody went, once the person read just that.</summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="read">What the person read of the same look.</param>
    public static string TakeOutWay(string words, string read) =>
        WhichWayRead.IsMatch(read) ? NothingDone.TakeOut(NobodySaw.Replace(words, "")) : words;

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

    /// <summary>"Woman 1 isn't seen now, and may be hidden", and not "woman 1 isn't at the gate now".</summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}(?:
            i\s+(?:do\s+not|don['’]t|can\s*not|can['’]t|can\s+no\s+longer|no\s+longer)\s+see\s+{{Who}}
               (?:\s*,?\s+who\b[^,.;!?]*)? |
            {{Who}}\s+(?:(?:is|are)(?:\s+not|n['’]t|\s+no\s+longer)\s+(?:to\s+be\s+)?(?:seen|visible|in\s+view|there) |
                (?:cannot|can\s+not|can['’]t|can\s+no\s+longer)\s+be\s+seen |
                (?:is|are)\s+(?:now\s+|still\s+)?{{Away}} | {{MayBe}}{{Away}} |
                (?:has|have)\s+(?:gone|left|disappeared)))
        (?:\s+(?:now|right\s+now|any\s*more|any\s+longer|here|there|at\s+the\s+moment|in\s+the\s+(?:photo|picture)))*
        {{NothingDone.Ends}}
        (?:\s*[,;]?\s+(?:(?:and|but|so)\s+)?(?:(?:he|she|they)\s+)?(?:is\s+|are\s+|{{MayBe}})
           {{Away}}{{NothingDone.Ends}})?
        {{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex NotSeen { get; }
}
