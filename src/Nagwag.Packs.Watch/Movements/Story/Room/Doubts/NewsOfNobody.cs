using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Members.Fixed;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Reading.Story;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Doubts;

/// <summary>
/// Follows what a look says of no one in particular: what stands open, that somebody may be there, and writing.
/// </summary>
/// <param name="untold">Where what is new of it goes.</param>
internal sealed class NewsOfNobody(UntoldSteps untold)
{
    private readonly MaybeSomebody _maybe = new();
    private readonly StandingBook _standing = new();
    private bool _hasWriting;

    /// <summary>The gates, doors and other fixed things that were opened or shut so far, the oldest first.</summary>
    public IReadOnlyList<StandingTurn> Turned => _standing.Turns;

    /// <summary>What last changed of the place, and when; none while nothing did.</summary>
    public (DateTimeOffset At, string Words)? Changed { get; private set; }

    /// <summary>Notes what is new of it in this look.</summary>
    /// <param name="reading">What the look says.</param>
    /// <param name="counted">How many people the program holds for sure and for maybe; none with no finder.</param>
    /// <param name="at">When its picture was taken, in UTC.</param>
    /// <param name="wereThere">How many people were known to be there before it.</param>
    public void Take(StoryReading reading, CountedPeople? counted, DateTimeOffset at, int wereThere)
    {
        _standing.Take(reading, at);
        if (reading.Changed.Length > 0 && StandingBook.IsNews(Turned, reading.Changed, reading.Changed, at))
        {
            if (ComparedWords.SayMore(reading.Changed, Changed?.Words ?? ""))
                untold.Note(null, at, StepKind.StandsOpen, reading.Changed, mustBeTold: false);
            Changed = (at, reading.Changed);
        }

        // Whoever the verdict has as a maybe gets a line of their own. That it couldn't count is for the AI to weigh,
        // unless its turn fails.
        if (_maybe.TakeNew(reading, counted, wereThere) is { } maybe)
            untold.Note(null, at, StepKind.MayBeSomebody, maybe, maybe.Length > 0 && counted is not { Maybes: > 0 });
        if (reading.WritingToYou && !_hasWriting)
            untold.Note(null, at, StepKind.WritingToYou, "", mustBeTold: true);
        _hasWriting = reading.WritingToYou;
    }
}
