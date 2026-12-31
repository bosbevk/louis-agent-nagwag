using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Naming;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;

/// <summary>The scene of a visit, and what the person calls everybody and everything in it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record TakenScene(Scene Scene, SceneNames Names);
