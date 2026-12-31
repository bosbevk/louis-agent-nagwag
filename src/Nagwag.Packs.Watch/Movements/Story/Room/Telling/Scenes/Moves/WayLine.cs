namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves;

/// <summary>One sentence of somebody's way.</summary>
/// <param name="Words">The sentence.</param>
/// <param name="IsDoubt">Whether it says that it may be somebody else from here on, so it is never left out.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record WayLine(string Words, bool IsDoubt);
