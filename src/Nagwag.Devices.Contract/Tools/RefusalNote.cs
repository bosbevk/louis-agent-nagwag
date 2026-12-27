using System.Text.Json;
using System.Text.Json.Nodes;
using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Tools;

/// <summary>
/// The note a tool's answer carries beside its words to say why the call was refused, in the answer's own
/// <c>_meta</c>. A person and a model read the words, and only a program reads this.
/// </summary>
/// <param name="Code">The refusal, by the name it travels by.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
public sealed record RefusalNote(string Code)
{
    /// <summary>What the note is called in an answer's <c>_meta</c>.</summary>
    public const string Key = "nagwag/refusal";

    /// <summary>How the note is written and read: a name it doesn't know, or one that is missing, is refused.</summary>
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>The <c>_meta</c> of an answer refused for this reason.</summary>
    public static JsonObject MetaOf(ToolRefusal why)
    {
        var note = new RefusalNote(why.Wire());
        return new JsonObject { [Key] = JsonSerializer.SerializeToNode(note, Wire) };
    }

    /// <summary>
    /// The refusal this <c>_meta</c> tells of. It comes from outside, so one that can't be read, or that nobody knows,
    /// is none.
    /// </summary>
    public static ToolRefusal? FindIn(JsonObject? meta)
    {
        try
        {
            return Find(meta?[Key]?.Deserialize<RefusalNote>(Wire)?.Code);
        }
        // A name that stands there twice, and a text with half of a letter pair in it, are found out only as they are
        // looked at, and neither is a JsonException.
        catch (Exception unreadable)
            when (unreadable is JsonException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>The refusal that travels by exactly this name, or none.</summary>
    private static ToolRefusal? Find(string? code)
    {
        foreach (var known in Enum.GetValues<ToolRefusal>())
            if (known.Wire() == code)
                return known;
        return null;
    }
}
