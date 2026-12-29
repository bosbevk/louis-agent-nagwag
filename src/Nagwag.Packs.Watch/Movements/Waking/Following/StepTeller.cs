using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Messages.Open;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Movements.Story.Things;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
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
/// <param name="story">All that is known of the visit.</param>
/// <param name="look">The look.</param>
/// <param name="word">The room for the first word about the visit, which ends once more is told than that has.</param>
internal sealed class StepTeller(AwakeParts parts, AwakeTeller teller, VisitBook visit, WakeLimits limits,
    StoryLook story, FollowedLook look, FirstWord word)
{
    /// <summary>What the person was told of already, by whomever.</summary>
    private readonly HashSet<RoomStep> _told = [];

    /// <summary>The look, with what an answer about its photo added.</summary>
    private FollowedLook _look = look;

    /// <summary>
    /// Whether the program tells every step of this look, since a sentence of the AI's was taken out that may have held
    /// one.
    /// </summary>
    private bool _tellsAll;

    /// <summary>What the program told them of this look; empty while it said nothing.</summary>
    private string _said = "";

    /// <summary>Whether there is something that has to be told and wasn't yet.</summary>
    public bool HasDue => ListDue().Count > 0;

    /// <summary>What the AI reads of the look, with what the program told of it until now.</summary>
    public string TellTheAi()
    {
        var knowsWhoCame = _said.Length == 0 ? parts.Turn.WasFirstTold : FirstWas.FindTold(_look, parts.Turn).Count > 0;
        return LookWords.Tell(_look, story.TellStory(), knowsWhoCame, _said.Trim(),
            [.. _look.InRoom.Untold.Where(step => !_told.Contains(step))], story.Open.TellTheAi());
    }

    /// <summary>An answer about the look's photo named these things of the safety list.</summary>
    public void TakeAnswered(IReadOnlyList<WatchedThing> things) => _look = story.TakeAnswered(_look, things);

    /// <summary>
    /// Tells in the program's own words all that has to be told and wasn't yet, in as many lines as that takes. Nobody
    /// is told of whom the first word named already.
    /// </summary>
    public void TellDue(DateTimeOffset movementAt, IReadOnlyList<Moved> moved)
    {
        if (!HasDue) return;

        // A first word that is being told comes before this, and may leave less to tell.
        word.Close();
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
    /// <param name="tellsAll">
    /// Whether a sentence was taken out of its words that may have held news, so the program tells every step of this
    /// look that it didn't tell yet.
    /// </param>
    public void TellEnd(DateTimeOffset movementAt, TurnEnd end, IReadOnlyList<Moved> moved, ModelRefusal? refused,
        bool tellsAll)
    {
        _tellsAll = tellsAll;
        if (end.Finding is Finding.SomethingNew or Finding.CannotTell && (end.GetUp || AddsTo(end.Answer)))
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

    /// <summary>All that has to be told and wasn't yet, the oldest first.</summary>
    private List<RoomStep> ListDue()
    {
        var first = FirstWas.FindTold(_look, parts.Turn);
        return
        [
            .. _look.InRoom.Untold.Where(step => (step.MustBeTold || MayBeLost(step)) && !_told.Contains(step) &&
                                                 !first.Contains(step))
        ];
    }

    /// <summary>Whether the AI's words for this step may have gone with a sentence that was taken out.</summary>
    private bool MayBeLost(RoomStep step) => _tellsAll && step.At == _look.InRoom.At;

    /// <summary>
    /// Whoever came is known to the person by the first word alone, so no later look tells of their coming again. The
    /// visit has it in our own words, with no number, since the person read none.
    /// </summary>
    private void NoteFirstTold()
    {
        List<RoomStep> first = [.. FirstWas.FindTold(_look, parts.Turn).Except(_told)];
        if (first.Count == 0) return;

        _told.UnionWith(first);
        story.NoteTold(_look.InRoom, first, CountWords.Tell(first.Count));
    }

    /// <summary>Whether these words hold anything that the program didn't tell.</summary>
    private bool AddsTo(string words) => _said.Length == 0 || ComparedWords.SayMore(words, _said);

    /// <summary>One line of the program's own, which offers the photo.</summary>
    private void TellInOneLine(DateTimeOffset movementAt, IReadOnlyList<Moved> moved, List<RoomStep> steps)
    {
        var (seen, words) = (_look.Seen, StepWords.Tell(steps));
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
        story.NoteTold(_look.InRoom, steps, words);
        parts.Log.Write(movementAt, AwakeLogMessage.ToldSteps);
    }

    /// <summary>
    /// The person read these words of the AI's. They count as told of every step, but for one that has to be told of a
    /// person with a number whom they don't name, or of a thing on the safety list that they don't name.
    /// </summary>
    private void NoteTold(ToldBefore words)
    {
        var names = new NamesSaid(words.Said);
        var added = words.Doubts?.Named.Select(person => person.TellName()).ToHashSet() ?? [];
        var things = ThingWords.FindIn(words.Said);
        List<RoomStep> read = [.. _look.InRoom.Untold.Where(step => !MayBeLost(step) && HasWordsFor(step))];
        _told.UnionWith(read);
        story.NoteTold(_look.InRoom, read, words.Said);

        bool HasWordsFor(RoomStep step)
        {
            if (step.Thing is { } thing) return things.Contains(thing);

            return !step.MustBeTold || !step.IsOfAPerson || !step.Who.Any(char.IsDigit) || names.HasName(step.Who) ||
                   added.Contains(step.Who);
        }
    }
}
