using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using LouisAgent.Choices;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Outside;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Reading.Form;

/// <summary>
/// The one form a model answers in, as JSON: what it is asked to keep to, and what an answer is read as. A model may
/// still send anything, so every rule of the form is looked at here.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class ReadingForm
{
    /// <summary>How the form is written: nothing missing, nothing extra, nothing twice.</summary>
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver()
    };

    /// <summary>The name the number of people has in the form.</summary>
    private static readonly string PeopleName =
        JsonNamingPolicy.SnakeCaseLower.ConvertName(nameof(PictureReading.People));

    /// <summary>The form as a model is asked for it.</summary>
    public static ChatResponseFormat Format { get; } = ChatResponseFormat.ForJsonSchema<PictureReading>(Wire);

    /// <summary>
    /// The reading in this answer about this many pictures, its words cleaned for a screen. An answer that isn't the
    /// form, or isn't filled in as it should be, is a failure and never read in part.
    /// </summary>
    public static PictureReading Read(string answer, int pictures, ReadingLimits limits)
    {
        if (Parse(answer) is not { } reading || !IsFilledIn(reading, pictures, limits.Held))
            throw new ReadingFailedException(ReadingFailure.NotTheForm);

        return reading with
        {
            Seen = [.. reading.Seen.Select(line => line with { What = Clean(line.What, limits.Held) })],
            CannotTell = [.. reading.CannotTell.Select(line => Clean(line, limits.Held))]
        };
    }

    /// <summary>The form these words hold, or none.</summary>
    private static PictureReading? Parse(string answer)
    {
        try
        {
            var reading = JsonSerializer.Deserialize<PictureReading>(answer, Wire);
            // .NET adds up "one, more_than_one" to a third answer, so the word itself is read.
            using var raw = JsonDocument.Parse(answer);
            return reading is not null && raw.RootElement.GetProperty(PeopleName).ValueEquals(reading.People.Wire())
                ? reading
                : null;
        }
        // The second is for words that can't even be written as bytes.
        catch (Exception failure) when (failure is JsonException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// Whether there is something in the form, in no more lines than it has room for, and every line can be read and
    /// names only pictures that were sent.
    /// </summary>
    private static bool IsFilledIn(PictureReading reading, int pictures, FormRoom room) =>
        reading.Seen.Count + reading.CannotTell.Count > 0
        && reading.Seen.Count <= room.Lines
        && reading.CannotTell.Count <= room.Lines
        // The serializer lets a null stand in a list.
        && reading.Seen.All(line => line is not null)
        && reading.CannotTell.All(line => line is not null && IsALine(line, room))
        && reading.Seen.All(line => IsALine(line.What, room) && ArePictures(line.Pictures, pictures));

    /// <summary>Whether these words say something, and no more than fits.</summary>
    private static bool IsALine(string words, FormRoom room) =>
        OutsideWords.CountLetters(words) <= room.Letters && !string.IsNullOrWhiteSpace(Clean(words, room));

    /// <summary>Whether these are the numbers of one or more of the pictures that were sent.</summary>
    private static bool ArePictures(IReadOnlyList<int> numbers, int pictures) =>
        numbers.Count > 0 && numbers.All(number => number >= 1 && number <= pictures);

    /// <summary>The words as a screen may show them.</summary>
    private static string Clean(string words, FormRoom room) => OutsideWords.Clean(words, room.Letters);
}
