using System.Text.Json;
using System.Text.Json.Serialization;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Bench.Cli.Spotting.Wire;

/// <summary>
/// What the spotter answers a turn with, as one JSON text: the boxes, whether something faint calls for a look, and how
/// much of the photo it went through. It names no photo, since whoever asked knows which one it asked about.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal sealed record SpotterReply(IReadOnlyList<SpottedBox> Boxes, bool CallsForALook, SpotterCare Care)
{
    /// <summary>Nothing missing, nothing extra, nothing twice.</summary>
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) }
    };

    /// <summary>The text for this answer.</summary>
    public static string Write(Spotted answer) =>
        JsonSerializer.Serialize(new SpotterReply(answer.Boxes, answer.CallsForALook, answer.Care), Json);

    /// <summary>The answer this text holds, for the photo that was asked about.</summary>
    /// <exception cref="JsonException">It can't be read, which is never the same as no box.</exception>
    public static Spotted Read(string text, PhotoToSpot photo)
    {
        var reply = Parse(text);
        // A box that isn't there, or a score that is none, would be counted or left out later without a word.
        if (reply is null || reply.Boxes.Any(box => box is not { Score: >= 0 and <= 1 })) throw new JsonException();

        return new Spotted(photo.Number, photo.TakenAt, reply.Boxes, reply.CallsForALook, reply.Care);
    }

    /// <summary>The record in this text. A place that lies outside the view is no better than broken JSON.</summary>
    private static SpotterReply? Parse(string text)
    {
        try
        {
            return JsonSerializer.Deserialize<SpotterReply>(text, Json);
        }
        catch (ArgumentException outside)
        {
            throw new JsonException(null, outside);
        }
    }
}
