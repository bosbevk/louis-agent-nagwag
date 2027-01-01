using System.Text.RegularExpressions;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Naming;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid;

/// <summary>
/// Takes out of an AI's words that somebody isn't seen now when the person read before this look that they are gone.
/// </summary>
internal static partial class GoneAlready
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    private const string Who =
        @"(?:(?<name>(?:man|woman|child|person)\s+\d{1,3})|the\s+(?:man|woman|child|person)|he|she|they)";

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
        return gone.Count == 0 ? words : NotSeen.Replace(words, part => IsOld(part) ? "" : part.Value);

        bool IsOld(Match part) => part.Groups["name"] is { Success: true } name
            ? gone.Contains(name.Value)
            : isNobodyElseAway;
    }

    /// <summary>"Woman 1 isn't seen now, and may be hidden", and not "woman 1 isn't at the gate now".</summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}(?:
            i\s+(?:do\s+not|don['’]t|can\s*not|can['’]t|can\s+no\s+longer|no\s+longer)\s+see\s+{{Who}} |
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
