using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Cli.Thinking.Spent;

/// <summary>
/// Finds the answer where a server wrote it in the wrong place: the whole form that was asked for, sent as a thought
/// with nothing beside it.
/// </summary>
internal static class ThoughtForm
{
    /// <summary>The form in these pieces' thoughts; none when it isn't there whole, or no form was asked for.</summary>
    public static string? Find(IEnumerable<AIContent> pieces, ChatResponseFormat? asked)
    {
        if (asked is not ChatResponseFormatJson { Schema: { } schema }) return null;

        var thought = string.Concat(pieces.OfType<TextReasoningContent>().Select(piece => piece.Text)).Trim();
        if (!thought.StartsWith('{')) return null;

        try
        {
            using var form = JsonDocument.Parse(thought);
            return Required(schema).All(name => form.RootElement.TryGetProperty(name, out _)) ? thought : null;
        }
        catch (JsonException)
        {
            // It only began as the form, so it is a thought like any other.
            return null;
        }
    }

    private static IEnumerable<string> Required(JsonElement schema) =>
        schema.TryGetProperty("required", out var names)
            ? names.EnumerateArray().Select(name => name.GetString()!)
            : [];
}
