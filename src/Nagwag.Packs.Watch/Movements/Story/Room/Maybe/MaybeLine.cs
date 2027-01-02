using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Maybe;

/// <summary>One line for the person about somebody who may be there, or may have been.</summary>
/// <param name="Words">The line.</param>
/// <param name="Photo">The photo it is about; none for one that only says who is gone.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record MaybeLine(string Words, EyePhoto? Photo)
{
    /// <summary>When the newest photo was taken that shows who is gone; none when that isn't known.</summary>
    public DateTimeOffset? GoneAt { get; init; }
}
