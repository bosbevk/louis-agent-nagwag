namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets;

/// <summary>Somebody's way in words, and its points for the drawing.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SheetMove(string Id, IReadOnlyList<string> Lines, IReadOnlyList<SheetPoint> Points);
