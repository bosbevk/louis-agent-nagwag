using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Cli.ModelView;

/// <summary>
/// Reads the arguments a model wrote for a tool as they were meant, by the tool's own schema. A small model writes one
/// word where a list goes, a list with one entry where one word goes, a choice in other letters, a number in quotes,
/// or null for what it leaves out.
/// </summary>
/// <remarks>
/// What can be read in one way only is changed, and anything else stays, so the tool refuses it. It runs before the
/// person is asked for a yes, so they see what will be done.
/// </remarks>
internal static class MeantArguments
{
    /// <summary>This piece of an answer; a copy when it is a call whose arguments were meant otherwise.</summary>
    /// <param name="piece">A piece of a model's answer.</param>
    /// <param name="tools">The tools it was offered.</param>
    public static AIContent Read(AIContent piece, IList<AITool>? tools)
    {
        if (piece is not FunctionCallContent { Arguments: { } written } call ||
            tools?.FirstOrDefault(tool => tool.Name == call.Name) is not AIFunctionDeclaration tool ||
            tool.JsonSchema.ValueKind is not JsonValueKind.Object ||
            !tool.JsonSchema.TryGetProperty("properties", out var parameters)) return piece;

        var meant = new Dictionary<string, object?>();
        foreach (var (name, value) in written)
        {
            var parameter = parameters.EnumerateObject()
                .FirstOrDefault(one => one.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            var json = value as JsonElement? ?? JsonSerializer.SerializeToElement(value);
            // Left out, so the tool's own value counts.
            if (json.ValueKind is JsonValueKind.Null) continue;

            if (parameter.Value.ValueKind is not JsonValueKind.Object) meant.TryAdd(name, value);
            else meant.TryAdd(parameter.Name, ReadAs(parameter.Value, json));
        }

        return new FunctionCallContent(call.CallId, call.Name, meant)
        {
            Exception = call.Exception,
            RawRepresentation = call.RawRepresentation,
            AdditionalProperties = call.AdditionalProperties
        };
    }

    /// <summary>The value as this parameter takes it, or as it stands when it can't be read as that.</summary>
    private static JsonElement ReadAs(JsonElement parameter, JsonElement value)
    {
        var types = ListTypes(parameter);
        if (types.Contains("array")) return value.ValueKind is JsonValueKind.Array ? value : ToList(value);
        if (value.ValueKind is JsonValueKind.Array && value.GetArrayLength() == 1) value = value[0];
        if (parameter.TryGetProperty("enum", out var choices)) return ToChoice(choices, value);

        var text = value.ValueKind is JsonValueKind.String ? value.GetString()!.Trim() : value.GetRawText();
        return value.ValueKind switch
        {
            JsonValueKind.Number when types.Contains("string") && !types.Contains("number") => Make(text),
            JsonValueKind.String when types.Contains("boolean") && bool.TryParse(text, out var isSo) => Make(isSo),
            JsonValueKind.String when types.Contains("integer") && long.TryParse(text, NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out var whole) => Make(whole),
            JsonValueKind.String when types.Contains("number") && double.TryParse(text, NumberStyles.Float,
                CultureInfo.InvariantCulture, out var number) => Make(number),
            _ => value
        };
    }

    /// <summary>A list of this one, or the list that stands in its words.</summary>
    private static JsonElement ToList(JsonElement value)
    {
        if (value.ValueKind is JsonValueKind.String && value.GetString()!.TrimStart().StartsWith('['))
        {
            try
            {
                return JsonSerializer.Deserialize<JsonElement>(value.GetString()!);
            }
            catch (JsonException)
            {
                // Words that only begin like a list.
            }
        }

        return Make(new[] { value });
    }

    /// <summary>The tool's own spelling of this choice.</summary>
    private static JsonElement ToChoice(JsonElement choices, JsonElement value)
    {
        if (value.ValueKind is not JsonValueKind.String) return value;

        var same = choices.EnumerateArray().FirstOrDefault(choice => choice.ValueKind is JsonValueKind.String &&
            choice.GetString()!.Equals(value.GetString()!.Trim(), StringComparison.OrdinalIgnoreCase));
        return same.ValueKind is JsonValueKind.String ? same : value;
    }

    private static List<string?> ListTypes(JsonElement parameter)
    {
        if (!parameter.TryGetProperty("type", out var type)) return [];

        return type.ValueKind is JsonValueKind.Array
            ? [.. type.EnumerateArray().Select(one => one.GetString())]
            : [type.GetString()];
    }

    private static JsonElement Make<T>(T value) => JsonSerializer.SerializeToElement(value);
}
