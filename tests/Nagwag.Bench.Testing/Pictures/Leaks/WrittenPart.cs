using System.Text.Json;

namespace Nagwag.Bench.Testing.Pictures.Leaks;

/// <summary>Reads a part of a request as whoever gets it does: the words alone, with no JSON around them.</summary>
internal static class WrittenPart
{
    /// <summary>The kinds of content that are words alone.</summary>
    private static readonly string[] Words = ["text", "functionCall", "functionResult"];

    /// <summary>Every text in it, also of JSON that stands in a text; the part itself when it is no JSON.</summary>
    public static IReadOnlyList<string> ReadTexts(string written)
    {
        if (Parse(written) is not { } json) return [written];

        using (json)
            return [.. ReadValues(json.RootElement).SelectMany(value => ReadTexts(value.Text))];
    }

    /// <summary>Whether a message holds a kind of content besides those.</summary>
    public static bool HoldsMoreThanWords(string message)
    {
        using var json = JsonDocument.Parse(message);
        return ReadValues(json.RootElement).Any(value => value.Name == "$type" && !Words.Contains(value.Text));
    }

    /// <summary>Every text in this JSON with the name it has there, and each name as a text of its own.</summary>
    private static IEnumerable<(string? Name, string Text)> ReadValues(JsonElement json, string? name = null) =>
        json.ValueKind switch
        {
            JsonValueKind.String => [(name, json.GetString()!)],
            JsonValueKind.Array => json.EnumerateArray().SelectMany(item => ReadValues(item)),
            JsonValueKind.Object => json.EnumerateObject()
                .SelectMany(item => ReadValues(item.Value, item.Name).Prepend((null, item.Name))),
            _ => []
        };

    /// <summary>The text as JSON that holds others; none when it is a text like any other.</summary>
    private static JsonDocument? Parse(string text)
    {
        if (text.TrimStart() is not ['{' or '[' or '"', ..]) return null;

        try
        {
            return JsonDocument.Parse(text);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
