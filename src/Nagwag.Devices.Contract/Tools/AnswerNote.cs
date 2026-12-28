using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Nagwag.Devices.Contract.Tools;

/// <summary>
/// How a note for a program is written into a tool's answer, in its <c>_meta</c>, and read back from it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class AnswerNote
{
    /// <summary>How a note is written and read: a name it doesn't know, or one that is missing, is refused.</summary>
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) }
    };

    /// <summary>A note as it stands in an answer.</summary>
    public static JsonNode? Write<TNote>(TNote note) => JsonSerializer.SerializeToNode(note, Wire);

    /// <summary>What stands under this key, or nothing when it is missing or can't be read as that.</summary>
    public static TValue? ReadFrom<TValue>(JsonObject? meta, string key)
    {
        try
        {
            return meta?[key] is { } there ? there.Deserialize<TValue>(Wire) : default;
        }
        // A name that stands there twice, a text with half of a letter pair in it, and a number its record refuses are
        // found out only as they are looked at, and none is a JsonException.
        catch (Exception unreadable)
            when (unreadable is JsonException or ArgumentException or InvalidOperationException)
        {
            return default;
        }
    }
}
