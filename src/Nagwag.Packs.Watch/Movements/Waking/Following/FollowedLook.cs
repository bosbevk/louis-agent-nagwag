using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Waking.Following;

/// <summary>One look the program began, once its photo was read and held against the visit.</summary>
/// <param name="InRoom">What is new in it, and all of before that is still untold.</param>
/// <param name="Seen">Its photo, and what the reader made of that.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record FollowedLook(RoomLook InRoom, TurnEnd Seen)
{
    /// <summary>How many photos came since the one read before it and were read by nobody.</summary>
    public int Skipped { get; init; }

    /// <summary>Whether its own photo shows something new, whatever is still untold of those before.</summary>
    public bool HasNews =>
        InRoom.Untold.Any(step => step.At == InRoom.At && (step.MustBeTold || !step.IsRepeat));

    /// <summary>
    /// Whether its photo clearly shows nobody, no animal, no vehicle and nothing new, and leaves nothing in doubt.
    /// </summary>
    public bool ShowsNothing =>
        InRoom is
        {
            MissesSomebody: false,
            Reading: { Count: 0, MostPeople: 0, WritingToYou: false, MayBeMore: false }
        } &&
        InRoom.Reading.CannotSee.Length == 0 && InRoom.Reading.Faults.Count == 0 &&
        !InRoom.Reading.Others.Any(other => other.IsAnimal || other.Kind is OtherKind.Vehicle) && !HasNews;

    /// <summary>
    /// Whether there is something an AI may have to tell. What it once found not worth telling isn't asked again, and
    /// neither is what somebody does over and over.
    /// </summary>
    public bool NeedsWords =>
        InRoom.Untold.Any(step => step.MustBeTold || (step.At == InRoom.At && !step.IsRepeat));
}
