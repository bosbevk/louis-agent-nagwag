using System.Text.Encodings.Web;
using System.Text.Json;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Json;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;

/// <summary>A scene as JSON. Every part stands in it, also an empty one.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class SceneJson
{
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,

        // "can't" stays readable for a model. Quotes and line ends are still escaped, and no web page shows this.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>The JSON, on one line.</summary>
    public static string Write(SceneSheet sheet)
    {
        var scene = new JsonScene(sheet.Place, sheet.Head, EntriesOf(sheet.People), EntriesOf(sheet.Animals),
            EntriesOf(sheet.Things), sheet.AlsoThere, sheet.Happened, sheet.Moved, sheet.NotTold, sheet.News,
            sheet.NotKnown);
        return JsonSerializer.Serialize(scene, Wire);
    }

    private static IReadOnlyList<JsonEntry> EntriesOf(IReadOnlyList<SheetEntry> entries) =>
    [
        .. entries.Select(one => new JsonEntry(one.Entry.Id.Tell(), one.Entry.Certainty.Wire(),
            one.Fields.ToDictionary(field => field.Name.Wire(),
                field => new JsonField(field.Value, field.SaidBy.Wire()))))
    ];
}
