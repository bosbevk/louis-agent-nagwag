namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Reading;

/// <summary>What came of reading a background file: the background, or why there is none.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record BackgroundRead(SceneBackground? Background, BackgroundFault Fault);
