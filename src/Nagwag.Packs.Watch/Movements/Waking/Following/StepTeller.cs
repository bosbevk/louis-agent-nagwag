using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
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
internal sealed class StepTeller(AwakeParts parts, AwakeTeller teller, VisitBook visit, WakeLimits limits,
    TimeProvider clock, VisitRoom room, FollowedLook look, FirstWord word)
{
    /// <summary>How the scene writes a time, since a visit can change within a minute.</summary>
    private const string ToTheSecond = "HH:mm:ss";

    /// <summary>What the person was told of already, by whomever.</summary>
    private readonly HashSet<RoomStep> _told = [];

    /// <summary>What the program told them of this look; empty while it said nothing.</summary>
    private string _said = "";

    /// <summary>Whether the visit heard of what matters in this look, which it does once.</summary>
    private bool _isWeighed;

    /// <summary>Whether the AI's turn ended with no finding, so nobody weighed what the look left open.</summary>
    private bool _isWithoutAnAnswer;

    /// <summary>Whether there is something that has to be told and wasn't yet.</summary>
    public bool HasDue => ListDue().Count > 0;

    /// <summary>Whether a warning is among it, which waits for nobody's words.</summary>
    public bool HasWarning => ListDue().Exists(step => step.IsWarning);

    /// <summary>
    /// The call the AI is woken with, with the scene of the visit and what the program told of the look until now.
    /// </summary>
    public WakeCall TellTheAi(WakeCall call, DoingReading? action = null)
    {
        var knowsWhoCame = _said.Length == 0 ? parts.Turn.WasFirstTold : FirstWas.FindTold(look, parts.Turn).Count > 0;
        // What the program told a moment ago is still new to the AI, which may have more to say of it.
        var (scene, names) = room.TakeScene(look.InRoom.Untold, clock.GetUtcNow(), limits.Scene.Background);
        parts.Turn.NoteScene(names);
        var written = limits.Scene.Write(scene, at => LocalTimes.Write(at, clock, ToTheSecond));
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
        while (due.Count > 0)
        {
            var fits = Math.Max(1, Enumerable.Range(1, due.Count)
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
        end = end with { MissesSomebody = look.InRoom.MissesSomebody };
        NoteWhatMatters();
        _isWithoutAnAnswer = end.Finding is null;
        if (end.Finding is Finding.SomethingNew or Finding.CannotTell && AddsTo(end.Answer))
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

    /// <summary>All that has to be told and wasn't yet, the oldest first.</summary>
    private List<RoomStep> ListDue()
    {
        var first = FirstWas.FindTold(look, parts.Turn);
        return
        [
            .. look.InRoom.Untold.Where(step => MustTell(step) && !_told.Contains(step) && !first.Contains(step))
        ];
    }

    /// <summary>
    /// Whether the person has to hear of it. That this look couldn't count the people is theirs to weigh when the AI
    /// didn't.
    /// </summary>
    private bool MustTell(RoomStep step) => step.MustBeTold ||
        (_isWithoutAnAnswer && step.Kind is StepKind.MayBeSomebody && step.At == look.InRoom.At);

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

    /// <summary>Whether these words hold anything that the program didn't tell.</summary>
    private bool AddsTo(string words) => _said.Length == 0 || ComparedWords.SayMore(words, _said);

    /// <summary>One line of the program's own, which offers the photo.</summary>
    private void TellInOneLine(DateTimeOffset movementAt, IReadOnlyList<Moved> moved, List<RoomStep> steps)
    {
        var (seen, words) = (look.Seen, StepWords.Tell(steps));
        // The program's words point at nothing by a letter, so only people get a box.
        var offered = new OfferedPhoto(seen.Seen!, seen.Marks?.KeepTold(""), seen.MostPeople, seen.Names!.Count);
        var hasPhoto = parts.Offered.TryKeep(offered);
        parts.Lines.DropSeen(moved);
        visit.NoteTold(seen.MostPeople);
        var news = new AwakeNews(movementAt, Said: null, Why: null, HasPhoto: hasPhoto, PhotoAt: seen.Seen!.TakenAt)
        {
            Steps = words
        };
        teller.Tell(news, hasPhoto ? offered : null);
        _told.UnionWith(steps);
        _said = $"{_said} {words}";
        room.NoteTold(look.InRoom with { Untold = steps }, words, clock.GetUtcNow());
        parts.Log.Write(movementAt, AwakeLogMessage.ToldSteps);
    }

    /// <summary>
    /// The person read these words of the AI's. They count as told of every step, but for one that has to be told of a
    /// person with a number whom they don't name.
    /// </summary>
    private void NoteTold(ToldBefore words)
    {
        var names = new NamesSaid(words.Said);
        var added = words.Doubts?.Named.Select(person => person.TellName()).ToHashSet() ?? [];
        List<RoomStep> read =
        [
            .. look.InRoom.Untold.Where(step => !step.MustBeTold || !step.IsOfAPerson ||
                                                !step.Who.Any(char.IsDigit) || names.HasName(step.Who) ||
                                                added.Contains(step.Who))
        ];
        _told.UnionWith(read);
        room.NoteTold(look.InRoom with { Untold = read }, words.Said, clock.GetUtcNow());
    }
}
