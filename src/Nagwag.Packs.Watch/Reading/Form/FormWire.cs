using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Nagwag.Packs.Watch.Reading.Form;

/// <summary>How each form a model answers in is written: nothing missing, nothing extra, nothing twice.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class FormWire
{
    /// <summary>The one way every form is written and read.</summary>
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver()
    };

    /// <summary>The form these words hold, or none.</summary>
    /// <param name="answer">What the model said.</param>
    /// <param name="choices">
    /// Each property of the form that is a choice: its name, and the word for what was read of it.
    /// </param>
    public static TForm? Parse<TForm>(string answer, params (string Name, Func<TForm, string> Word)[] choices)
        where TForm : class
    {
        try
        {
            var form = JsonSerializer.Deserialize<TForm>(answer, Options);
            // .NET adds up "one, more_than_one" to a third answer, so each word itself is read.
            using var raw = JsonDocument.Parse(answer);
            return form is not null && choices.All(choice => Says(raw.RootElement, choice.Name, choice.Word(form)))
                ? form
                : null;
        }
        // The second is for words that can't even be written as bytes.
        catch (Exception failure) when (failure is JsonException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// All that an answer says before this list, closed as a form of its own; none when the list was never begun.
    /// </summary>
    public static string? FindBefore(string list, string answer)
    {
        var bytes = Encoding.UTF8.GetBytes(answer);
        // It is told that more may come, so it reads up to where the answer broke off.
        var reader = new Utf8JsonReader(bytes, isFinalBlock: false, state: default);
        try
        {
            while (reader.Read())
            {
                if (reader is not { TokenType: JsonTokenType.PropertyName, CurrentDepth: 1 } ||
                    !reader.ValueTextEquals(list))
                    continue;

                var before = Encoding.UTF8.GetString(bytes.AsSpan(0, (int)reader.TokenStartIndex));
                return $"{before.TrimEnd().TrimEnd(',')}}}";
            }
        }
        catch (JsonException)
        {
            // It is no form before any list either.
        }

        return null;
    }

    /// <summary>
    /// Whether what is written of this choice is just this word. One left out is fine here: the form was only read if
    /// it may be left out.
    /// </summary>
    private static bool Says(JsonElement form, string choice, string word) =>
        !form.TryGetProperty(JsonNamingPolicy.SnakeCaseLower.ConvertName(choice), out var written) ||
        written.ValueEquals(word);
}
