namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;

/// <summary>A point of the background, in the drawing's own units, from its top left corner.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal readonly record struct DrawnPoint(double X, double Y);
