using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Messages.Scene.Holes;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets.Lines;

/// <summary>Whom the person wasn't told of yet, on one line.</summary>
internal static class NewsLine
{
    /// <summary>
    /// The newest ones with their time, and how many came before them; "nothing" when there are none.
    /// </summary>
    public static string Tell(IReadOnlyList<SceneNews> news, Func<DateTimeOffset, string> tellTime, SceneLimits limits)
    {
        if (news.Count == 0) return MessageText.Format(SceneMessage.Nothing);

        var told = news.TakeLast(limits.News).Select(one =>
            $"{tellTime(one.At)} {one.Who?.Tell() ?? one.What?.TellWords(limits.WordsLetters)}");
        var before = new SceneCountHoles(news.Count - limits.News);
        return string.Join(", ", before.Number > 0
            ? told.Prepend(MessageText.Format(SceneMessage.MoreBefore, before))
            : told);
    }
}
