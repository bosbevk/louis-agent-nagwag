using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using LouisAgent.Choices;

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
    /// <param name="choice">The name of the form's one property that is a choice.</param>
    /// <param name="read">Gives that choice of a form that was read.</param>
    public static TForm? Parse<TForm, TChoice>(string answer, string choice, Func<TForm, TChoice> read)
        where TForm : class
        where TChoice : struct, Enum
    {
        try
        {
            var form = JsonSerializer.Deserialize<TForm>(answer, Options);
            // .NET adds up "one, more_than_one" to a third answer, so the word itself is read.
            using var raw = JsonDocument.Parse(answer);
            var name = JsonNamingPolicy.SnakeCaseLower.ConvertName(choice);
            return form is not null && raw.RootElement.GetProperty(name).ValueEquals(read(form).Wire()) ? form : null;
        }
        // The second is for words that can't even be written as bytes.
        catch (Exception failure) when (failure is JsonException or ArgumentException)
        {
            return null;
        }
    }
}
