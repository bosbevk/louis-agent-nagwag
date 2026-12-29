using System.Text;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Outside;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Movements.Waking.Lines;

/// <summary>
/// Tells the person what came of a movement: the AI's words, or why nobody could look, and with it whether the sensors'
/// own line is still needed. One loop alone uses it, but for the first word of a visit, which runs beside that loop's
/// turn and ends before the turn's own end is told.
/// </summary>
/// <param name="parts">What the waking works with.</param>
/// <param name="visit">The visit that goes on, which knows what was said of it already.</param>
/// <param name="limits">How much of an answer is shown.</param>
/// <param name="clock">The time.</param>
/// <param name="isQuiet">Whether the person asked for quiet.</param>
internal sealed class AwakeTeller(AwakeParts parts, VisitBook visit, WakeLimits limits, TimeProvider clock,
    Func<bool> isQuiet)
{
    private readonly NameWall _names = new(parts.People);

    /// <summary>The short lines that say the watching goes on, which every line told here puts off.</summary>
    public SignOfLifeWatch Signs { get; } = new(parts.Host, parts.Log, limits, clock, isQuiet);

    /// <summary>What the person was told last; none when nothing was yet.</summary>
    public ToldBefore? Before { get; private set; }

    /// <summary>Whether the last turn came to nothing, which the person knows by then.</summary>
    public bool LastFailed { get; private set; }

    /// <summary>Whether the person was told the credit is used up, and not yet that there is credit again.</summary>
    private bool _outOfCredit;

    /// <summary>
    /// Tells who the first small copy of a new visit's photo shows, while the AI still looks at that photo. It only
    /// ever adds: when nothing comes of it, nothing is said and the turn goes on as it would.
    /// </summary>
    /// <param name="movementAt">When the movement began.</param>
    /// <param name="isNew">Whether this turn is the visit's first, the only one this is for.</param>
    /// <param name="photo">What takes the turn's one photo, and says when the person asked for quiet since.</param>
    /// <param name="marks">Hears which offer it made, for the marks that a later reading finds.</param>
    /// <param name="stop">The stop of the whole watch.</param>
    public async Task TellFirstAsync(DateTimeOffset movementAt, bool isNew, PhotoAttempt photo, LateMarks marks,
        CancellationToken stop)
    {
        if (!isNew || !parts.CanLook || parts.First is not { } first) return;

        try
        {
            var looked = await first.LookAsync(photo,
                () => parts.Log.Write(movementAt, AwakeLogMessage.FirstThinks), stop);
            if (looked is not var (taken, sight) || photo.IsHushed) return;

            var offered = new OfferedPhoto(taken, Marks: null, Counted(sight.Count));
            var hasPhoto = parts.Offered.TryKeep(offered);
            visit.NoteTold(offered.People);
            Tell(new AwakeNews(movementAt, Said: null, Why: null, HasPhoto: hasPhoto, First: sight,
                PhotoAt: taken.TakenAt), hasPhoto ? offered : null);
            parts.Turn.NoteFirstTold();
            if (hasPhoto) marks.NoteOffered(offered.Id);
        }
        catch (Exception fault) when (!stop.IsCancellationRequested)
        {
            parts.Log.WriteFault(movementAt, fault);
        }
    }

    /// <summary>
    /// Whether the day's brake lets a look begin. Past it the person hears that it stopped, and near it they are warned
    /// once while the look goes on.
    /// </summary>
    public bool MayAfford(DateTimeOffset movementAt, DayBrake brake)
    {
        if (brake.IsReached)
        {
            TellSkipped(movementAt, NoLook.DayFull);
            return false;
        }

        if (brake.TakeWarning() && !isQuiet())
            Tell(new AwakeNews(movementAt, Said: null, NoLook.DayNearlyFull), photo: null);
        return true;
    }

    /// <summary>How long it waits after a look that failed before it tries the next one by itself.</summary>
    public TimeSpan RestAfterAFailure =>
        _outOfCredit ? WakeLimits.AfterNoCredit : WakeLimits.AfterAFailure;

    /// <summary>
    /// Says once that the credit is used up, and once that there is credit again. Whether the turn ends with that,
    /// since with no credit there is nothing more to tell of it.
    /// </summary>
    private bool TellCredit(DateTimeOffset movementAt, ModelRefusal? refused)
    {
        if (refused is not ModelRefusal.CreditUsedUp)
        {
            if (!_outOfCredit || refused is not null) return false;

            _outOfCredit = false;
            Tell(new AwakeNews(movementAt, Said: null, NoLook.CreditBack), photo: null);
            return false;
        }

        LastFailed = true;
        Signs.NoteFailed();
        parts.Lines.GiveUp();
        if (!_outOfCredit) Tell(new AwakeNews(movementAt, Said: null, NoLook.NoCredit), photo: null);
        _outOfCredit = true;
        parts.Log.Write(movementAt, NoLook.NoCredit);
        return true;
    }

    /// <summary>What moved gets no turn, and the person hears why.</summary>
    public void TellSkipped(DateTimeOffset movementAt, NoLook why)
    {
        visit.Skip();
        TellNoLook(movementAt, why);
    }

    /// <summary>So many people, as a count the visit goes by.</summary>
    private static PeopleSeen Counted(int people) => people > 1 ? PeopleSeen.MoreThanOne : PeopleSeen.One;

    /// <summary>
    /// Tells how a turn ended, in the AI's words only when it ended the turn and its photo came. A turn it never ended
    /// loses nobody its photo shows: the program tells of them.
    /// </summary>
    /// <param name="movementAt">When the movement began.</param>
    /// <param name="end">What the turn's tools left.</param>
    /// <param name="moved">What moved that it was for.</param>
    /// <param name="refused">Why the model gave the turn no answer; none when it did.</param>
    public void TellEnd(DateTimeOffset movementAt, TurnEnd end, IReadOnlyList<Moved> moved, ModelRefusal? refused)
    {
        if (TellCredit(movementAt, refused)) return;
        if (end.Reading is { } reading) visit.NoteSeen(reading.People);
        if (end is { Finding: null, Trouble: null, Seen: not null, Reading.People: var counted } &&
            (IsAnybody(counted) || visit.ShowsMore(end.MostPeople) || end.HasNewsOfSomebody))
        {
            // The person hears of no failure here. What the AI said last stays its note, since it said nothing now.
            LastFailed = false;
            NoteLooked(movementAt, end);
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
        var why = Troubles.WhyNoWords(end, isAnEnd, parts.CanLook);
        LastFailed = why is not null;
        if (why is { } trouble)
        {
            // After the first word said who is there, that it couldn't tell would take that back.
            TellNoLook(movementAt, trouble, end.EyeSaid, isWhoSaid: parts.Turn.WasFirstTold);
            return;
        }

        NoteLooked(movementAt, end);

        // From here on the turn's photo was read.
        if (end.Finding is Finding.NothingNew)
        {
            parts.Log.Write(movementAt, TellOfPeople(movementAt, end, moved));
            return;
        }

        // Only a photo that was seen stands in for the sensors' line.
        parts.Lines.DropSeen(moved);
        visit.NoteTold(end.Reading!.People);

        // The next photo has letters of its own, so the AI's note of what it told has none.
        var plain = marks.TakeOutAll(said).Trim();
        var offered = end.Seen is { } photo
            ? new OfferedPhoto(photo, end.Marks?.KeepTold(said), end.MostPeople, end.Names?.Count ?? 0)
            : null;
        var hasPhoto = offered is not null && parts.Offered.TryKeep(offered);
        // A letter with no photo to look at points nowhere.
        if (!hasPhoto) said = plain;
        var names = end.Names ?? [];
        var doubts = Doubts.Find(names, said, inFull);
        Before = new ToldBefore(clock.GetUtcNow(), plain, doubts);
        Tell(new AwakeNews(movementAt, said, Why: null, HasPhoto: hasPhoto, Doubts: doubts, InFull: inFull,
            PhotoAt: end.Seen?.TakenAt), hasPhoto ? offered : null);
        parts.Lines.Withdraw(moved);
        NoteTold([.. names.Where(new NamesSaid(said).Has).Union(doubts?.Named ?? [])]);
        parts.Log.Write(movementAt, AwakeLogMessage.Told);
    }

    /// <summary>
    /// The AI has no word for the person: it found nothing worth telling, or never ended its turn. Nothing is told only
    /// when the photo shows the people the person was told of, nobody in it has an unsure number, and nobody came whom
    /// they weren't told of. The reader's form says so, never the AI's word. Anybody else is told of here.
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
        // Whoever only may be one of before may as well be somebody new, and somebody else may have taken the place of
        // one who went, so no count keeps either quiet.
        var isNews = end.HasNewsOfSomebody;
        visit.NoteTold(form.People);
        // No words of the AI's point at anything here, so only people are marked.
        var offered = new OfferedPhoto(photo, end.Marks?.KeepTold(""), end.MostPeople, end.Names?.Count ?? 0);
        var hasPhoto = (showsMore || isNews) && parts.Offered.TryKeep(offered);
        if (hasPhoto || isNews)
        {
            if (hasPhoto && IsAnybody(form.People)) parts.Lines.DropSeen(moved);
            else ShowLine(end, moved);
            var news = new AwakeNews(movementAt, Said: null, Why: null, HasPhoto: hasPhoto, Sees: end.MostPeople,
                Names: end.Names, PhotoAt: photo.TakenAt);
            Tell(news, hasPhoto ? offered : null);
            // The line shown just now may have been kept for later, and these words told the person of it.
            parts.Lines.Withdraw(moved);
            NoteTold(news.NamesRead);
            if (!news.TellsNames) parts.People.NoteCounted(end.Names ?? []);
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
    private void Tell(AwakeNews news, OfferedPhoto? photo)
    {
        Signs.NoteLine();
        parts.Host.Tell(news, new NewsOrigin(visit.WokenBy, photo?.Id));
    }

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

    /// <summary>
    /// Tells why nobody could look, unless this visit had that already or <paramref name="isWhoSaid"/>: they read who
    /// is there. The log always has it.
    /// </summary>
    public void TellNoLook(DateTimeOffset movementAt, NoLook why, string? eyeSaid = null, bool isWhoSaid = false)
    {
        // The sensors' line first, as it would have been had nobody been there to look.
        parts.Lines.GiveUp();
        Signs.NoteFailed();
        // Quiet first, so a reason nobody heard isn't counted as told.
        if (!isWhoSaid && !isQuiet() && visit.TryTell(why))
        {
            var tries = Signs.Sensors is SensorsNow.Notices;
            Tell(new AwakeNews(movementAt, Said: null, why, eyeSaid) { TriesAgain = tries }, photo: null);
        }

        parts.Log.Write(movementAt, why);
    }

    /// <summary>A look came to something. After a failure the person heard of, they hear that it sees again.</summary>
    private void NoteLooked(DateTimeOffset movementAt, TurnEnd end)
    {
        if (visit.NoteLooked(end.Seen is not null) && !isQuiet())
            Tell(new AwakeNews(movementAt, Said: null, NoLook.SeesAgain), photo: null);
        Signs.NoteLooked(end);
    }
}
