using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Messages.Reader;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Reading.Form;

/// <summary>
/// The form a model says in what pictures show, as JSON: what it is asked to keep to, and what an answer is read as. A
/// model may still send anything, so every part of the form is looked at, and one that is wrong costs itself alone.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class ReadingForm
{
    /// <summary>The form as a model is asked for it.</summary>
    public static ChatResponseFormat Format { get; } =
        ChatResponseFormat.ForJsonSchema<PictureReading>(FormWire.Options);

    /// <summary>
    /// The reading in this answer, its words cleaned for a screen. When a part of it was lost it says so among what
    /// can't be told, so nobody takes a part for the whole. An answer that is no form, or has nothing in it that can be
    /// used, is a failure.
    /// </summary>
    /// <param name="answer">What the model said.</param>
    /// <param name="pictures">How many pictures it was sent.</param>
    /// <param name="limits">What the reading is held to.</param>
    /// <param name="listsSomebody">Whether the same answer lists people, who are worth something by themselves.</param>
    public static PictureReading Read(string answer, int pictures, ReadingLimits limits, bool listsSomebody = false)
    {
        using var form = Open(answer);
        if (form?.RootElement is not { ValueKind: JsonValueKind.Object } root) throw Fail(FormFault.NoForm);

        var reading = new ReadingParts(root, pictures, limits.Held).Read();
        // That nobody is there is worth nothing when no line stands beside it: an empty form says that too.
        var isEmpty = reading.Seen.Count + reading.CannotTell.Count == 0 &&
                      reading.People is not (PeopleSeen.One or PeopleSeen.MoreThanOne);
        if (isEmpty && !listsSomebody) throw Fail(FormFault.NothingInIt);
        if (reading.Faults.Count == 0) return reading;

        return reading with { CannotTell = [.. reading.CannotTell, MessageText.Format(ReaderMessage.PartLost)] };
    }

    /// <summary>The answer as JSON; none when it is none, or can't even be written as bytes.</summary>
    private static JsonDocument? Open(string answer)
    {
        try
        {
            return JsonDocument.Parse(answer);
        }
        catch (Exception failure) when (failure is JsonException or ArgumentException)
        {
            return null;
        }
    }

    private static ReadingFailedException Fail(FormFault fault) => new(ReadingFailure.NotTheForm) { Fault = fault };
}
