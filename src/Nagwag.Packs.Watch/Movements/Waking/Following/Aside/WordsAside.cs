using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Outside;
using Nagwag.Packs.Watch.People;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Aside;

/// <summary>
/// Keeps words of the AI's with the event alone, when the person knows of something newer by the time they come.
/// </summary>
internal static class WordsAside
{
    /// <summary>Keeps them with the photo of their look, as clean as if they were told.</summary>
    /// <param name="parts">What the waking works with.</param>
    /// <param name="limits">How long they may be.</param>
    /// <param name="look">The look they are about.</param>
    /// <param name="movementAt">When the movement began.</param>
    /// <param name="told">The words, as far as the look bears them out.</param>
    /// <param name="marks">What was marked in the photo.</param>
    public static void Keep(AwakeParts parts, WakeLimits limits, FollowedLook look, DateTimeOffset movementAt,
        string told, LabelledMarks? marks)
    {
        var clean = new NameWall(parts.People)
            .TakeOut(OriginWords.TakeOut(OutsideWords.Clean(told, limits.AnswerLetters)));
        var news = new AwakeNews(movementAt, marks?.TakeOutAll(clean) ?? clean, Why: null, PhotoAt: look.InRoom.At)
        {
            People = look.InRoom.People
        };
        parts.Host.KeepAside(news, look.Seen.Seen!);
        parts.Log.Write(movementAt, AwakeLogMessage.KeptAside);
    }
}
