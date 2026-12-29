using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Waking.Turns;

namespace Nagwag.Packs.Watch.Movements.Waking.Following;

/// <summary>One look the program began, once its photo was read and held against the visit.</summary>
/// <param name="InRoom">What is new in it, and all of before that is still untold.</param>
/// <param name="Seen">Its photo, and what the reader made of that.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record FollowedLook(RoomLook InRoom, TurnEnd Seen)
{
    /// <summary>
    /// Whether there is something an AI may have to tell. What it once found not worth telling isn't asked again, and
    /// neither is what somebody does over and over.
    /// </summary>
    public bool NeedsWords =>
        InRoom.Untold.Any(step => step.MustBeTold || (step.At == InRoom.At && !step.IsRepeat));
}
