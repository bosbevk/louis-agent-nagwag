namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Json;

/// <summary>One of the scene, with each field by its name.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal sealed record JsonEntry(string Id, string Certainty, IReadOnlyDictionary<string, JsonField> Fields);
