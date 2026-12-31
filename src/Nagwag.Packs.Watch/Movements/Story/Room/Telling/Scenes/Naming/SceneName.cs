namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Naming;

/// <summary>What the person reads for one id of a scene.</summary>
/// <param name="Id">The id, such as P1.</param>
/// <param name="Name">The name, such as "man 1" or "the backpack".</param>
/// <param name="IsTheirsAlone">Whether nobody else has that name, as anybody may be "a man".</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SceneName(string Id, string Name, bool IsTheirsAlone);
