using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Json;

/// <summary>A scene as its JSON has it, with the same words as the text.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal sealed record JsonScene(string Place, string Head, IReadOnlyList<JsonEntry> People,
    IReadOnlyList<JsonEntry> Animals, IReadOnlyList<JsonEntry> Things, string AlsoThere,
    IReadOnlyList<SheetHappening> Happened, IReadOnlyList<SheetMove> Moved, string NotTold, string New,
    string NotKnown);
