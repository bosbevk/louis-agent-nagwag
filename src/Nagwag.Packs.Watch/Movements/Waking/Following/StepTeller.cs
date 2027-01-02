using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain.Warned;
using Nagwag.Packs.Watch.Movements.Waking.Following.Aside;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Lines.Maybe;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Before;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid.Parked;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Movements.Waking.Following;

/// <summary>
/// Tells the person what is new in one look: in the AI's words when they come, and in the program's own for all that
/// has to be told and that the AI left out or was too late for.
/// </summary>
/// <param name="parts">What the waking works with.</param>
/// <param name="teller">What tells the AI's own words.</param>
/// <param name="visit">The visit that goes on, which knows how many people the person was told of.</param>
/// <param name="limits">How long one line may be.</param>
/// <param name="clock">The time.</param>
/// <param name="room">All that is known of the visit.</param>
/// <param name="look">The look.</param>
/// <param name="word">The room for the first word about the visit, which ends once more is told than that has.</param>
/// <param name="last">What the person last read of everybody in the visit.</param>
internal sealed class StepTeller(AwakeParts parts, AwakeTeller teller, VisitBook visit, WakeLimits limits,
    TimeProvider clock, VisitRoom room, FollowedLook look, FirstWord word, LastTold last)
{
    /// <summary>How the scene writes a time, since a visit can change within a minute.</summary>
    private const string ToTheSecond = "HH:mm:ss";

    /// <summary>What the person was told of already, by whomever.</summary>
    private readonly HashSet<RoomStep> _told = [];

    private readonly BorneOutWords _borneOut = new();

    /// <summary>What the program told them of this look, as an AI reads it; empty while it said nothing.</summary>
    private string _said = "";

    /// <summary>The same as the person reads it.</summary>
    private string _read = "";

    /// <summary>Whether the visit heard of what matters in this look, which it does once.</summary>
    private bool _isWeighed;

    /// <summary>Whether the AI's turn ended with no finding, so nobody weighed what the look left open.</summary>
    private bool _isWithoutAnAnswer;

    /// <summary>Whether there is something that has to be told and wasn't yet.</summary>
    public bool HasDue => ListDue().Count > 0;

    /// <summary>Whether the program told the person anything of this look.</summary>
    public bool HasTold => _said.Length > 0;

    /// <summary>Whether somebody came whom the person wasn't told of yet, so even old words are news.</summary>
    private bool HasFirstWord => ListDue().Exists(step => step is { IsOfAPerson: true, Kind: StepKind.Came });

    /// <summary>Whether a warning is among it, which waits for nobody's words.</summary>
    public bool HasWarning => ListDue().Exists(step => step.IsWarning);

    /// <summary>It is the same look, in which a close-up showed more. What was told of it stays told.</summary>
    public void SeeCloser(FollowedLook closer) => look = closer;

    /// <summary>
    /// The call the AI is woken with, with the scene of the visit and what the program told of the look until now.
    /// </summary>
    public WakeCall TellTheAi(WakeCall call, DoingReading? action = null)
    {
        var knowsWhoCame = _said.Length == 0 ? parts.Turn.WasFirstTold : FirstWas.FindTold(look, parts.Turn).Count > 0;
        // What the program told a moment ago is still new to the AI, which may have more to say of it.
        var (scene, names) = room.TakeScene(look.InRoom.Untold, clock.GetUtcNow(), limits.Scene.Background);
        parts.Turn.NoteScene(names);
        _borneOut.NoteWoken(scene, action, names);
        // Who left long ago and hands nobody saw only invite the AI to tell of them once more.
        var written = limits.Scene.Write(scene.KeepNews(), at => LocalTimes.Write(at, clock, ToTheSecond));
        return call with
        {
            Looked = LookWords.Tell(look, written, names, knowsWhoCame, _said.Trim(), action),
            Names = names
        };
    }

    /// <summary>
    /// Tells in the program's own words all that has to be told and wasn't yet, in as many lines as that takes. Nobody
    /// is told of whom the first word named already.
    /// </summary>
    public void TellDue(DateTimeOffset movementAt, IReadOnlyList<Moved> moved)
    {
        if (!HasDue) return;

        // A first word that is being told comes before this, and may leave less to tell.
        word.Close();
        NoteWhatMatters();
        var due = ListDue();
        if (due.Count > 0) teller.TellSeesAgain(movementAt);
        TellMaybeMore(movementAt, moved, due);
        // A line offers one photo, so it tells of that one alone. What may be so has a line of its own, behind all that
        // is sure in the same photo.
        due = [.. due.OrderBy(step => step.At).ThenBy(step => step.ShownAt).ThenBy(step => step.IsWarning)];
        while (due.Count > 0)
        {
            var alike = due.TakeWhile(step => (step.At, step.ShownAt, step.IsWarning) ==
                                              (due[0].At, due[0].ShownAt, due[0].IsWarning)).Count();
            var fits = Math.Max(1, Enumerable.Range(1, alike)
                .TakeWhile(count => StepWords.Tell(due[..count]).Length <= limits.AnswerLetters).LastOrDefault());
            TellInOneLine(movementAt, moved, due[..fits]);
            due.RemoveRange(0, fits);
        }
    }

    /// <summary>
    /// Tells how the turn ended. The AI's words are told unless the program was first and they add nothing to that;
    /// whoever they don't name is then told of by the program.
    /// </summary>
    /// <param name="movementAt">When the movement began.</param>
    /// <param name="end">What the turn's tools left.</param>
    /// <param name="moved">What moved that it was for.</param>
    /// <param name="refused">Why the model gave the turn no answer; none when it did.</param>
    public void TellEnd(DateTimeOffset movementAt, TurnEnd end, IReadOnlyList<Moved> moved, ModelRefusal? refused)
    {
        var (borneOut, told) = (look.BearOut(end.Answer), "");
        if (borneOut.Length > 0) told = _borneOut.Keep(borneOut, look.InRoom, end.Answers);
        NoteWhatMatters();
        // Words that only say that nothing can be told weigh nothing either.
        _isWithoutAnAnswer = end.Finding is null || (borneOut.Length > 0 && told.Length == 0);
        if (told.Length > 0 && end.IsPast && !BorneOutWords.Warns(told) && !HasFirstWord)
        {
            WordsAside.Keep(parts, limits, look, movementAt, told, end.Marks);
            told = "";
        }

        end = end with
        {
            MissesSomebody = look.InRoom.MissesSomebody,
            IsEmptyToTheFinder = look.IsEmptyToTheFinder,
            Answer = KeepNew(told),
            // Nobody is told who of a crowd may be one of before.
            Names = look.InRoom.IsOfAll ? [] : end.Names?.Select(NoteSentence).ToList()
        };
        if (end.Finding is Finding.SomethingNew or Finding.CannotTell && end.Answer.Length > 0)
        {
            var before = teller.Before;
            teller.TellEnd(movementAt, end, moved, refused);
            // The same words told again are a note of their own, so it goes by the note and not by its words.
            if (teller.Before is { } words && !ReferenceEquals(words, before)) NoteTold(words);
            TellDue(movementAt, moved);
            NoteFirstTold();
            return;
        }

        TellDue(movementAt, moved);
        NoteFirstTold();
        // The program has told what there is, so to the rest of the waking this look found nothing more.
        var nothingMore = end with { Finding = Finding.NothingNew, Answer = "", IsFollowed = true };
        teller.TellEnd(movementAt, nothingMore, moved, refused);
    }

    /// <summary>
    /// The same person, with no sentence of their own still to come when the program said already that they may be one
    /// of before, or that they aren't.
    /// </summary>
    private SeenPerson NoteSentence(SeenPerson person)
    {
        var wasSaid = _told.Any(step => step is { Kind: StepKind.NotPlaced or StepKind.TurnedOutNew, Of: { } one } &&
                                        one.Number == person.Number &&
                                        (person.Number is not null || one.Stranger == person.Stranger));
        return wasSaid ? person with { HasWaited = false, CameUnheard = false } : person;
    }

    /// <summary>
    /// Has the next offer ask again when this look shows something that matters. Who came that the first word named
    /// already was asked about with that word.
    /// </summary>
    private void NoteWhatMatters()
    {
        if (_isWeighed) return;

        _isWeighed = true;
        var first = FirstWas.FindTold(look, parts.Turn);
        if (look.InRoom.Untold.Any(step => step.AsksAgain && step.At == look.InRoom.At && !first.Contains(step)))
            visit.AskAgain();
    }

    /// <summary>
    /// All that has to be told and wasn't yet, the oldest first, with what goes along with it. That alone is never due.
    /// </summary>
    private List<RoomStep> ListDue()
    {
        var first = FirstWas.FindTold(look, parts.Turn);
        List<RoomStep> left = [.. look.InRoom.Untold.Where(step => !_told.Contains(step) && !first.Contains(step))];
        if (!left.Exists(MustTell)) return [];

        // Beside a car that came, one that was parked there would read as if it came too.
        var hasCarCome = left.Exists(HasCome);
        return left.FindAll(step => MustTell(step) ||
                                    (step.GoesAlong && !hasCarCome && step.At == look.InRoom.At));
    }

    private static bool HasCome(RoomStep step) => step is { Kind: StepKind.Came, Of.HasCome: true };

    /// <summary>
    /// Whether the person has to hear of it. That this look couldn't count the people is theirs to weigh when the AI
    /// didn't, but for maybes of the verdict, who have a line of their own.
    /// </summary>
    private bool MustTell(RoomStep step) => step.MustBeTold ||
        (_isWithoutAnAnswer && step.Kind is StepKind.MayBeSomebody && step.At == look.InRoom.At &&
         look.InRoom.Counted is not { Maybes: > 0 });

    /// <summary>
    /// Whoever came is known to the person by the first word alone, so no later look tells of their coming again. The
    /// visit has it in our own words, with no number, since the person read none.
    /// </summary>
    private void NoteFirstTold()
    {
        List<RoomStep> first = [.. FirstWas.FindTold(look, parts.Turn).Except(_told)];
        if (first.Count == 0) return;

        _told.UnionWith(first);
        room.NoteTold(look.InRoom with { Untold = first }, CountWords.Tell(first.Count), clock.GetUtcNow());
    }

    /// <summary>
    /// These words without what the person read already, of this look or last of the same people and animals, and
    /// without each one of a crowd.
    /// </summary>
    private string KeepNew(string words)
    {
        var kept = NewSentences.TakeOutToldAnimals(CrowdWords.TakeOutEach(words, look.InRoom), look.InRoom);
        kept = GoneCars.TakeOutRead(ParkedThere.TakeOutRead(kept, _read), _read);
        kept = last.TakeOut(GoneAlready.TakeOutRead(kept, _read), look.InRoom);
        return _said.Length == 0 ? kept : NewSentences.Keep(kept, $"{_said} {_read}", look.InRoom);
    }

    /// <summary>
    /// When everybody in the photo just came and more may be there, one line tells of them all, and nothing more is
    /// said of the doubt.
    /// </summary>
    private void TellMaybeMore(DateTimeOffset movementAt, IReadOnlyList<Moved> moved, List<RoomStep> due)
    {
        var came = due.FindAll(step => step is { IsOfAPerson: true, Kind: StepKind.Came } && step.At == look.InRoom.At);
        if (look.InRoom.Counted is not { Maybes: > 0 } counted) return;
        if (came.Count == 0 || came.Count != look.InRoom.People.Count) return;

        // The warnings among the due come right behind this line, so it leaves out what they say.
        List<Sighting> sure = [.. came.Select(step => WarnedParts.LeaveOut(step, due))];
        var words = SeveralWords.TellMaybeMore(sure, counted.Others, counted.Most);
        TellInOneLine(movementAt, moved, came, words);
        parts.Story?.Judge?.Maybes.NoteTold(look.Seen.Seen!);
        due.RemoveAll(came.Contains);
    }

    /// <summary>One line of the program's own, which offers the photo that shows what it tells.</summary>
    /// <param name="movementAt">When the movement began.</param>
    /// <param name="moved">What moved that it was for.</param>
    /// <param name="steps">What it tells, all of one photo.</param>
    /// <param name="unsure">Its words when they hold a doubt; left out, the room has them.</param>
    private void TellInOneLine(DateTimeOffset movementAt, IReadOnlyList<Moved> moved, List<RoomStep> steps,
        string? unsure = null)
    {
        var (offered, words) = (look.Offer(steps[0], parts.Story?.Judge), StepWords.Tell(steps));
        var plain = unsure ?? room.TellPlainly(steps);
        var hasPhoto = parts.Offered.TryKeep(offered);
        parts.Lines.DropSeen(moved);
        visit.NoteTold(look.Seen.MostPeople);
        var news = new AwakeNews(movementAt, Said: null, Why: null, HasPhoto: hasPhoto, PhotoAt: offered.Photo.TakenAt)
        {
            Steps = plain,
            // The way somebody went comes from the boxes, and no model read a set for it.
            IsOfASet = steps[0].ShownAt is null && look.FindSeen(steps[0]).IsOfASet,
            // Nobody has to get up for a parked car, but one that came or drives is worth a look.
            Asks = hasPhoto && steps.Any(step => HasCome(step) || step.IsACarsWay),
            IsUnsure = unsure is not null || steps[0].IsWarning
        };
        teller.Tell(news, hasPhoto ? offered : null);
        _told.UnionWith(steps);
        last.Note(steps, plain);
        (_said, _read) = ($"{_said} {words}", $"{_read} {plain}");
        room.NoteTold(look.InRoom with { Untold = steps }, words, clock.GetUtcNow());
        NoteRead(steps);
        parts.Log.Write(movementAt, AwakeLogMessage.ToldSteps);
    }

    /// <summary>After the person read that nobody is left, no old maybe of the same people comes behind it.</summary>
    private void NoteRead(List<RoomStep> told) => parts.Story?.Judge?.Maybes.NoteRead(look.InRoom.People.Count,
        look.InRoom.SaysAllAreGone(told) ? look.InRoom.At : null);

    /// <summary>
    /// The person read these words of the AI's. They count as told of every step, but for one that has to be told of a
    /// person with a number whom they don't name, and for a way somebody went that they don't tell.
    /// </summary>
    private void NoteTold(ToldBefore words)
    {
        var names = new NamesSaid(words.Said);
        var added = Doubts.ListRead(look.Seen.Names ?? [], words.Said, words.Doubts)
            .Select(person => person.TellName()).ToHashSet();
        List<RoomStep> read =
        [
            .. look.InRoom.Untold.Where(step => !step.IsOfACrowd && step.IsReadIn(words.Said) &&
                (!step.MustBeTold || !step.IsOfAPerson || !step.Who.Any(char.IsDigit) ||
                 names.HasName(step.Who) || added.Contains(step.Who)))
        ];
        _told.UnionWith(read);
        last.Note(words.Said, look.InRoom);
        room.NoteTold(look.InRoom with { Untold = read }, words.Said, clock.GetUtcNow());
        NoteRead(read);
    }
}
