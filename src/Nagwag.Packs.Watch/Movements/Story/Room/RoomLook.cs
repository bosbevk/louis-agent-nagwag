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
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record RoomLook(DateTimeOffset At, StoryReading Reading, IReadOnlyList<SeenPerson> People,
    IReadOnlyList<RoomStep> Untold)
{
    /// <summary>Whether somebody who was there isn't in it, and isn't told of as gone yet.</summary>
    public bool MissesSomebody { get; init; }

    /// <summary>How much is untold, for a log say, and nothing a model said.</summary>
    public override string ToString() => $"{nameof(RoomLook)}, {Untold.Count} untold";
}
