using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Outside;

namespace Nagwag.Packs.Watch.Movements.Waking.Lines;

/// <summary>
/// Tells the person what came of a movement: the AI's words, or why nobody could look, and with it whether the sensors'
/// own line is still needed. One loop alone uses it.
/// </summary>
/// <param name="parts">What the waking works with.</param>
/// <param name="visit">The visit that goes on, which knows what was said of it already.</param>
/// <param name="limits">How much of an answer is shown.</param>
/// <param name="clock">The time.</param>
/// <param name="isQuiet">Whether the person asked for quiet.</param>
internal sealed class AwakeTeller(AwakeParts parts, VisitBook visit, WakeLimits limits, TimeProvider clock,
    Func<bool> isQuiet)
{
    /// <summary>What the person was told last; none when nothing was yet.</summary>
    public ToldBefore? Before { get; private set; }

    /// <summary>Whether the last turn came to nothing.</summary>
    public bool LastFailed { get; private set; }

    /// <summary>Tells how a turn ended, in the AI's words only when it ended the turn and its photo came.</summary>
    public void TellEnd(DateTimeOffset movementAt, TurnEnd end, IReadOnlyList<Moved> moved)
    {
        if (end.Seen is not null) visit.NoteSeen();
        NoLook? why = end.Finding is null ? end.Trouble ?? NoLook.AiFailed : end.Trouble;
        LastFailed = why is not null;
        if (why is { } trouble)
        {
            TellNoLook(movementAt, trouble, end.EyeSaid);
            return;
        }

        // Only a photo that was seen stands in for the sensors' line.
        if (end.Seen is null) parts.Lines.GiveUp();
        else parts.Lines.Saw(moved);

        if (end.Finding is Finding.NothingNew)
        {
            // Its photo goes with it: only one the person was told of is kept.
            parts.Log.Write(movementAt, AwakeLogMessage.NothingNew);
            return;
        }

        var said = OutsideWords.Clean(end.Answer, limits.AnswerLetters).Trim();
        Before = new ToldBefore(clock.GetUtcNow(), said);
        var hasPhoto = end.Seen is { } photo && parts.Offered.TryKeep(photo);
        parts.Host.Tell(new AwakeNews(movementAt, said, Why: null, HasPhoto: hasPhoto));
        parts.Log.Write(movementAt, AwakeLogMessage.Told);
    }

    /// <summary>Tells why nobody could look, unless this visit had that already. The log always has it.</summary>
    public void TellNoLook(DateTimeOffset movementAt, NoLook why, string? eyeSaid = null,
        DateTimeOffset? looksAgainAt = null)
    {
        // The sensors' line first, as it would have been had nobody been there to look.
        parts.Lines.GiveUp();
        if (visit.TryTell(why) && !isQuiet())
            parts.Host.Tell(new AwakeNews(movementAt, Said: null, why, eyeSaid, LooksAgainAt: looksAgainAt));
        parts.Log.Write(movementAt, why);
    }
}
