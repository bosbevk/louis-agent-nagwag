namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets;

/// <summary>Where their feet were at a time, in percent from the left and from the top.</summary>
/// <param name="Time">When, as the person reads times.</param>
/// <param name="X">How far from the left.</param>
/// <param name="Y">How far from the top.</param>
/// <param name="IsAfterBreak">Whether the way from the point before it isn't known, or isn't told.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SheetPoint(string Time, int X, int Y, bool IsAfterBreak);
