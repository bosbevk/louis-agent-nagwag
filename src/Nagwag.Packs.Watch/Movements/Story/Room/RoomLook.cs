using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Movements.Story.Room.Doubts;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Members.Fixed;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.Story;

namespace Nagwag.Packs.Watch.Movements.Story.Room;

/// <summary>What one look came to, once it was held against all that is known of the visit.</summary>
/// <param name="At">When its picture was taken, in UTC.</param>
/// <param name="Reading">What the reader said.</param>
/// <param name="People">The people in it, by their numbers, from left to right.</param>
/// <param name="Untold">
/// All that happened and the person wasn't told of, of earlier looks too, the oldest first. None of it is that nothing
/// changed.
/// </param>
/// <param name="Before">What the reader said of the look before it; none for the first of a visit.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record RoomLook(DateTimeOffset At, StoryReading Reading, IReadOnlyList<SeenPerson> People,
    IReadOnlyList<RoomStep> Untold, StoryReading? Before)
{
    /// <summary>Whether somebody who was there isn't in it, and isn't told of as gone yet.</summary>
    public bool MissesSomebody { get; init; }

    /// <summary>The gates, doors and other fixed things that were opened or shut in this visit so far.</summary>
    public IReadOnlyList<StandingTurn> Turned { get; init; } = [];

    /// <summary>
    /// Whether the animals and things in it are as they were in the look before, and nothing is out of sight that
    /// wasn't then.
    /// </summary>
    public bool IsAsBefore =>
        !Untold.Any(step => step.At == At) && Reading.Others.All(StandsWhereItStood) &&
        !ComparedWords.SayMore(Reading.CannotSee, Before?.CannotSee ?? "");

    /// <summary>
    /// Whether what the reader can't see, or a thing it names, may be a person, however often it said so before.
    /// </summary>
    public bool MayHoldAPerson => MarkKinds.MayMeanAPerson(Reading.CannotSee) ||
        Reading.Others.Any(one => MarkKinds.MayMeanAPerson($"{one.Name} {one.Does}"));

    /// <summary>What the person was told of the visit before this look, the oldest first.</summary>
    public IReadOnlyList<string> Told { get; init; } = [];

    /// <summary>About how many people there are when they are too many to tell of one by one; none else.</summary>
    public int? CrowdOf { get; init; }

    /// <summary>Whether its people are told of as one, now or as they went, and only a warning names one.</summary>
    public bool IsOfAll => CrowdOf is not null || Untold.Any(step => step.Kind is StepKind.AllGone);

    /// <summary>How many people the verdict holds for sure and for maybe; none where no person finder looks.</summary>
    internal CountedPeople? Counted { get; init; }

    /// <summary>
    /// Whether the look leaves it open if somebody is there. With a verdict that says it; without one the look couldn't
    /// count them, counted more than it pointed out, lost a part, or speaks of what may be a person.
    /// </summary>
    public bool IsMaybe => Counted is { } counted
        ? counted.Maybes > 0
        : Reading.Count is null || Reading.MostPeople > Reading.Persons.Count || Reading.MayBeMore ||
          MaybeSomebody.Find(Reading).Length > 0;

    /// <summary>Whether these steps of it tell that somebody went, and nobody is left or still looked for.</summary>
    internal bool SaysAllAreGone(IEnumerable<RoomStep> told) => People.Count == 0 && !MissesSomebody &&
        told.Any(step => step is { IsOfAPerson: true, Kind: StepKind.Left or StepKind.LostSight }
            or { Kind: StepKind.AllGone });

    /// <summary>
    /// Whether one of its kind was in this place in the look before. With no places nothing says it moved.
    /// </summary>
    private bool StandsWhereItStood(StoryOther now) =>
        Before?.Others.Any(then => then.Kind == now.Kind &&
            (now.Area is not { } here || then.Area is not { } there || Overlap.AreAlike(here, there))) is true;

    /// <summary>How much is untold, for a log say, and nothing a model said.</summary>
    public override string ToString() => $"{nameof(RoomLook)}, {Untold.Count} untold";
}
