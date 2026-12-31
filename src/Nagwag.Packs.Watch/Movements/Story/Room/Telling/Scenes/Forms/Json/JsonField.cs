namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Json;

/// <summary>What one field says, and who says it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal sealed record JsonField(string Is, string SaidBy);
