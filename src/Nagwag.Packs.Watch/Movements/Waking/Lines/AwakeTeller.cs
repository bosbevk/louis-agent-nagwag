using System.Text;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Outside;
using Nagwag.Packs.Watch.People;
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
    /// <summary>The most people of whom one line says that they only look like one of before.</summary>
    private const int MostTooSure = 3;

    private readonly NameWall _names = new(parts.People);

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
        if (end is { Finding: null, Trouble: null, Seen: not null, Reading.People: var counted } &&
            (IsAnybody(counted) || visit.ShowsMore(end.MostPeople)))
        {
            // The person hears of no failure here. What the AI said last stays its note, since it said nothing now.
            LastFailed = false;
            TellOfPeople(movementAt, end, moved);
            parts.Log.Write(movementAt, AwakeLogMessage.NeverEnded);
            return;
        }

        var marks = end.Marks ?? new LabelledMarks([]);
        var (said, inFull) = MakeFitToTell(end, marks);
        // Words that show nothing on the screen tell the person nothing, and neither does a letter that only points.
        var isAnEnd = end.Finding is Finding.NothingNew ||
                      (end.Finding is not null &&
                       marks.TakeOutAll(said).EnumerateRunes().Any(Rune.IsLetterOrDigit));
        NoLook? why = isAnEnd ? end.Trouble : end.Trouble ?? NoLook.AiFailed;
        LastFailed = why is not null;
        if (why is { } trouble)
        {
            TellNoLook(movementAt, trouble, end.EyeSaid);
            return;
        }

        if (end is { Finding: Finding.NothingNew, Seen: not null, Reading: not null })
        {
            parts.Log.Write(movementAt, TellOfPeople(movementAt, end, moved));
            return;
        }

        // Only a photo that was seen stands in for the sensors' line.
        if (end.Reading is { } told)
        {
            parts.Lines.DropSeen(moved);
            visit.NoteTold(told.People);
        }
        else parts.Lines.GiveUp();

        // The next photo has letters of its own, so the AI's note of what it told has none.
        var plain = marks.TakeOutAll(said).Trim();
        Before = new ToldBefore(clock.GetUtcNow(), plain);
        var offered = end.Seen is { } photo
            ? new OfferedPhoto(photo, end.Marks?.KeepTold(said), end.MostPeople, end.Names?.Count ?? 0)
            : null;
        var hasPhoto = offered is not null && parts.Offered.TryKeep(offered);
        // A letter with no photo to look at points nowhere.
        if (!hasPhoto) said = plain;
        var tooSure = FindTooSure(end.Names ?? [], said, inFull);
        NoteTold([.. (end.Names ?? []).Where(new NamesSaid(said).Has).Union(tooSure)]);
        Tell(new AwakeNews(movementAt, said, Why: null, HasPhoto: hasPhoto,
            OnlyLooksLike: tooSure.Count > 0 ? tooSure : null, InFull: inFull), hasPhoto ? offered : null);
        parts.Log.Write(movementAt, AwakeLogMessage.Told);
    }

    /// <summary>
    /// Those of before whom these words name as if it is surely them. Whom the person didn't read of is looked for in
    /// all the words, since the AI they ask may tell of them.
    /// </summary>
    private static List<SeenPerson> FindTooSure(IReadOnlyList<SeenPerson> people, string said, string? inFull)
    {
        var (read, all) = (new NamesSaid(said), new NamesSaid(inFull ?? said));
        return
        [
            .. people.Where(person => person.OnlyLooksAlike).Where(person =>
            {
                var words = read.Has(person) ? read : all;
                return words.Has(person) && !words.SaysLooksLike(person);
            }).Take(MostTooSure)
        ];
    }

    /// <summary>
    /// The AI has no word for the person: it found nothing worth telling, or never ended its turn. Nothing is told only
    /// when the photo shows the people the person was told of, and nobody in it has an unsure number. The reader's form
    /// says so, never the AI's word. Anybody else is told of here.
    /// </summary>
    /// <remarks>
    /// The list of people and their numbers can only have more told. All that keeps something from the person goes by
    /// the reader's count.
    /// </remarks>
    /// <returns>What came of a turn that found nothing new, for the log.</returns>
    private AwakeLogMessage TellOfPeople(DateTimeOffset movementAt, TurnEnd end, IReadOnlyList<Moved> moved)
    {
        var (photo, form) = (end.Seen!, end.Reading!);
        var showsMore = visit.ShowsMore(end.MostPeople);
        // Whoever only may be one of before may as well be somebody new, so no count keeps them quiet.
        var isUnsure = end.Names?.Any(person => person.IsUnsure) is true;
        visit.NoteTold(form.People);
        // No words of the AI's point at anything here, so only people are marked.
        var offered = new OfferedPhoto(photo, end.Marks?.KeepTold(""), end.MostPeople, end.Names?.Count ?? 0);
        var hasPhoto = (showsMore || isUnsure) && parts.Offered.TryKeep(offered);
        if (hasPhoto || isUnsure)
        {
            if (hasPhoto && IsAnybody(form.People)) parts.Lines.DropSeen(moved);
            else ShowLine(end, moved);
            var news = new AwakeNews(movementAt, Said: null, Why: null, HasPhoto: hasPhoto, Sees: end.MostPeople,
                Names: end.Names);
            if (news.TellsNames) NoteTold(news.Names!);
            Tell(news, hasPhoto ? offered : null);
            return AwakeLogMessage.ToldByTheProgram;
        }

        if (!showsMore && !form.WritingToYou && IsAnybody(form.People))
        {
            // Its photo goes with it: only one the person was told of is kept.
            parts.Lines.DropSeen(moved);
            return AwakeLogMessage.NothingNew;
        }

        ShowLine(end, moved);
        return AwakeLogMessage.NothingNewButLine;
    }

    /// <summary>
    /// Shows the sensors' line of what moved. After a turn that never ended and whose reader counted nobody, the next
    /// ones are shown as well, as after any that failed.
    /// </summary>
    private void ShowLine(TurnEnd end, IReadOnlyList<Moved> moved)
    {
        if (end.Finding is null && !IsAnybody(end.Reading!.People)) parts.Lines.GiveUp();
        else parts.Lines.ShowSeen(moved);
    }

    /// <summary>Tells the person this, and with it which sensors and which kept photo it is about.</summary>
    private void Tell(AwakeNews news, OfferedPhoto? photo) =>
        parts.Host.Tell(news, new NewsOrigin(visit.WokenBy, photo?.Id));

    /// <summary>The person reads these names now, so from here on they are somebody of before.</summary>
    private void NoteTold(IReadOnlyList<SeenPerson> named)
    {
        foreach (var person in named) parts.People.NoteTold(person);
    }

    /// <summary>Whether the reader counted anybody for sure.</summary>
    private static bool IsAnybody(PeopleSeen people) => people is PeopleSeen.One or PeopleSeen.MoreThanOne;

    /// <summary>
    /// The AI's answer as the person reads it: cleaned, with no name and no letter that nobody and nothing was given,
    /// and cut to its bound, where it ends whole. When that leaves anything out, all of it comes beside it, with no
    /// letter, since the photo has none for what the person didn't read.
    /// </summary>
    private (string Said, string? InFull) MakeFitToTell(TurnEnd end, LabelledMarks marks)
    {
        var whole = marks.TakeOutUnknown(_names.TakeOut(OutsideWords.Clean(end.Answer, int.MaxValue)));
        var said = CutTo(limits.AnswerLetters);
        return said.Length == whole.Trim().Length
            ? (said, null)
            : (said, marks.TakeOutAll(CutTo(WakeLimits.MostLettersKept)).Trim());

        string CutTo(int letters)
        {
            var cut = OutsideWords.Clean(whole, letters);
            // Ending at a whole word also keeps half a number from reading as somebody else's.
            return (cut.Length == whole.Length ? cut : CutLine.End(whole, marks.TakeOutHalf(cut))).Trim();
        }
    }

    /// <summary>Tells why nobody could look, unless this visit had that already. The log always has it.</summary>
    public void TellNoLook(DateTimeOffset movementAt, NoLook why, string? eyeSaid = null,
        DateTimeOffset? looksAgainAt = null)
    {
        // The sensors' line first, as it would have been had nobody been there to look.
        parts.Lines.GiveUp();
        if (visit.TryTell(why) && !isQuiet())
            Tell(new AwakeNews(movementAt, Said: null, why, eyeSaid, LooksAgainAt: looksAgainAt), photo: null);
        parts.Log.Write(movementAt, why);
    }
}
