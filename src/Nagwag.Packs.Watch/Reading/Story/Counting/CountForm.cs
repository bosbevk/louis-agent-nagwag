using System.Text.Json;
using System.Text.Json.Nodes;
using LouisAgent.Choices;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.Story.Parsing;
using static Nagwag.Packs.Watch.Reading.Story.StoryForm;

namespace Nagwag.Packs.Watch.Reading.Story.Counting;

/// <summary>The few fields a model answers in when it is asked only who is there.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class CountForm
{
    /// <summary>The most people an answer is believed to count.</summary>
    private const int MostCounted = 30;

    /// <summary>The most letters of what is there.</summary>
    private const int MostLetters = 120;

    private static readonly JsonElement Whole =
        ((ChatResponseFormatJson)ChatResponseFormat.ForJsonSchema<Answer>(FormWire.Options)).Schema!.Value;

    /// <summary>The form as a model is asked for it, with a word for each of this many close-ups.</summary>
    public static ChatResponseFormat FormatFor(int closeUps)
    {
        var form = JsonObject.Create(Whole)!;
        // The question writes these words with a space, so the form does too.
        form["properties"]![NameOf(nameof(Answer.Seen))]!["enum"] = new JsonArray(
            [.. Enum.GetValues<PhotoClearness>().Select(seen => JsonValue.Create(seen.Wire().Replace('_', ' ')))]);
        var words = form["properties"]![NameOf(nameof(Answer.Closeups))]!.AsObject();
        (words["minItems"], words["maxItems"]) = (closeUps, closeUps);
        if (closeUps == 0) TakeOut(form, NameOf(nameof(Answer.Closeups)));
        return ChatResponseFormat.ForJsonSchema(JsonSerializer.SerializeToElement(form), nameof(CountReading));
    }

    /// <summary>What this answer says. One with no number of people says nothing, and is a failure.</summary>
    public static CountReading Read(string answer)
    {
        using var form = AnswerJson.Open(answer).Form;
        if (form is null) throw new ReadingFailedException(ReadingFailure.NotTheForm) { Fault = FormFault.NoForm };

        var (root, fields) = (form.RootElement, new FormFields());
        if (FormFields.FindNumber(root, NameOf(nameof(Answer.People))) is not (>= 0 and <= MostCounted and var people))
            throw new ReadingFailedException(ReadingFailure.NotTheForm) { Fault = FormFault.PartMissing };

        return new CountReading(fields.FindChoice<PhotoClearness>(root, NameOf(nameof(Answer.Seen))),
            fields.FindWords(root, NameOf(nameof(Answer.What)), MostLetters) ?? "", people,
            root.TryGetProperty(NameOf(nameof(Answer.Closeups)), out var words) &&
            words.ValueKind is JsonValueKind.Array
                ? [.. words.EnumerateArray().Select(word => FormFields.ChoiceIn(word, CloseUpSeen.Unclear))]
                : []);
    }

    /// <summary>The form's parts, in the order they are answered.</summary>
    private sealed record Answer(PhotoClearness Seen, IReadOnlyList<CloseUpSeen> Closeups, string What, int People);
}
