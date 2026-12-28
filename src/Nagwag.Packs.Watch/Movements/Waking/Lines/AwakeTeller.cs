using System.Text;
using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Outside;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Form;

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

    /// <summary>Whether the last turn came to nothing, which the person knows by then.</summary>
    public bool LastFailed { get; private set; }

    /// <summary>
    /// Tells how a turn ended, in the AI's words only when it ended the turn and its photo came. A turn it never ended
    /// loses nobody its photo shows: the program tells of them.
    /// </summary>
    public void TellEnd(DateTimeOffset movementAt, TurnEnd end, IReadOnlyList<Moved> moved)
    {
        if (end.Reading is { } reading) visit.NoteSeen(reading.People);
        if (end is
            {
                Finding: null, Trouble: null, Seen: { } seen,
                Reading: { People: PeopleSeen.One or PeopleSeen.MoreThanOne } shown
            })
        {
            // The person hears of no failure here. What the AI said last stays its note, since it said nothing now.
            LastFailed = false;
            TellOfPeople(movementAt, seen, shown, moved);
            parts.Log.Write(movementAt, AwakeLogMessage.NeverEnded);
            return;
        }

        var said = OutsideWords.Clean(end.Answer, limits.AnswerLetters).Trim();
        // Words that show nothing on the screen tell the person nothing.
        var isAnEnd = end.Finding is Finding.NothingNew ||
                      (end.Finding is not null && said.EnumerateRunes().Any(Rune.IsLetterOrDigit));
        NoLook? why = isAnEnd ? end.Trouble : end.Trouble ?? NoLook.AiFailed;
        LastFailed = why is not null;
        if (why is { } trouble)
        {
            TellNoLook(movementAt, trouble, end.EyeSaid);
            return;
        }

        if (end is { Finding: Finding.NothingNew, Seen: { } nothingIn, Reading: { } form })
        {
            parts.Log.Write(movementAt, TellOfPeople(movementAt, nothingIn, form, moved));
            return;
        }

        // Only a photo that was seen stands in for the sensors' line.
        if (end.Reading is { } told)
        {
            parts.Lines.DropSeen(moved);
            visit.NoteTold(told.People);
        }
        else parts.Lines.GiveUp();

        Before = new ToldBefore(clock.GetUtcNow(), said);
        var hasPhoto = end.Seen is { } photo && parts.Offered.TryKeep(photo);
        parts.Host.Tell(new AwakeNews(movementAt, said, Why: null, HasPhoto: hasPhoto));
        parts.Log.Write(movementAt, AwakeLogMessage.Told);
    }

    /// <summary>
    /// The AI has no word for the person: it found nothing worth telling, or never ended its turn. Nothing is told only
    /// when the photo shows the people the person was told of. The reader's form says so, never the AI's word. Anybody
    /// else is told of here.
    /// </summary>
    /// <returns>What came of a turn that found nothing new, for the log.</returns>
    private AwakeLogMessage TellOfPeople(DateTimeOffset movementAt, EyePhoto photo, PictureReading form,
        IReadOnlyList<Moved> moved)
    {
        var showsMore = visit.ShowsMore(form.People);
        visit.NoteTold(form.People);
        if (showsMore && parts.Offered.TryKeep(photo))
        {
            parts.Lines.DropSeen(moved);
            parts.Host.Tell(new AwakeNews(movementAt, Said: null, Why: null, HasPhoto: true, Sees: form.People));
            return AwakeLogMessage.ToldByTheProgram;
        }

        if (!showsMore && !form.WritingToYou && form.People is PeopleSeen.One or PeopleSeen.MoreThanOne)
        {
            // Its photo goes with it: only one the person was told of is kept.
            parts.Lines.DropSeen(moved);
            return AwakeLogMessage.NothingNew;
        }

        parts.Lines.ShowSeen(moved);
        return AwakeLogMessage.NothingNewButLine;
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
