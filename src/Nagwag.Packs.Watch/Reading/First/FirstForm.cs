using System.Text.Json;
using LouisAgent.Choices;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People.Kinds;
using Nagwag.Packs.Watch.Reading.People.Places;

namespace Nagwag.Packs.Watch.Reading.First;

/// <summary>
/// The very short form a model answers in at first sight: four fields, each looked at here, and from a model that gives
/// places a box round each person after them. Whatever is wrong with a box costs that box alone.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class FirstForm
{
    /// <summary>The most boxes that are asked for and read, so the answer stays a quick one.</summary>
    public const int MostBoxes = 5;

    /// <summary>The most people an answer is believed to count.</summary>
    private const int MostCounted = 30;

    /// <summary>What the list of boxes is called on the wire.</summary>
    private static readonly string BoxesName =
        JsonNamingPolicy.SnakeCaseLower.ConvertName(nameof(PlacedSight.Boxes));

    private static readonly ChatResponseFormat Plain = FormatOf(typeof(FirstSight));
    private static readonly ChatResponseFormat Placed = FormatOf(typeof(PlacedSight));

    /// <summary>The form as a model is asked for it, with boxes only when it gives places.</summary>
    public static ChatResponseFormat FormatFor(bool givesPlaces) => givesPlaces ? Placed : Plain;

    /// <summary>What these words say at first sight. What isn't the form is a failure.</summary>
    /// <param name="said">What the model said.</param>
    /// <param name="seen">How it counted places in the small copy; none when it was asked for no boxes.</param>
    public static FirstSight Read(string said, PlaceScale? seen)
    {
        var (rest, boxes) = seen is null ? (said, []) : TakeOutBoxes(said);
        var form = FormWire.Parse<FirstSight>(rest, (nameof(FirstSight.Who), sight => sight.Who.Wire()),
            (nameof(FirstSight.Where), sight => sight.Where.Wire()));
        if (form is not { Count: >= 0 and <= MostCounted })
            throw new ReadingFailedException(ReadingFailure.NotTheForm) { Fault = FormFault.NoForm };

        return seen is null ? form : form with { Boxes = Check(boxes, form, seen) };
    }

    /// <summary>
    /// The four fields as a form of their own, and the boxes. An answer that breaks off in the boxes, or has something
    /// else in their place, has none.
    /// </summary>
    private static (string Fields, IReadOnlyList<SaidPlace> Boxes) TakeOutBoxes(string said)
    {
        try
        {
            var fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(said, FormWire.Options);
            if (fields is null || !fields.Remove(BoxesName, out var boxes)) return (said, []);

            return (JsonSerializer.Serialize(fields, FormWire.Options), boxes.ValueKind is JsonValueKind.Array
                ? [.. boxes.EnumerateArray().Where(box => !KindForm.SaysAnimal(box)).Select(PlacedForm.PlaceOf)]
                : []);
        }
        // The second is for words that can't even be written as bytes.
        catch (Exception failure) when (failure is JsonException or ArgumentException)
        {
            return (FormWire.FindBefore(BoxesName, said) ?? said, []);
        }
    }

    /// <summary>
    /// The boxes that pass the checks every mark has, no more than there are people; none at all when none does. Each
    /// is called what the people are, since nobody has a number yet.
    /// </summary>
    private static LabelledMarks? Check(IReadOnlyList<SaidPlace> boxes, FirstSight sight, PlaceScale seen)
    {
        var kind = sight.Who switch
        {
            FirstWho.Man => MarkKind.Man,
            FirstWho.Woman => MarkKind.Woman,
            FirstWho.Child => MarkKind.Child,
            _ => MarkKind.Person
        };
        var said = boxes.Select((box, at) => new SaidMark(kind.Wire(), box, PersonAt: at));
        var passed = MarkCheck.Check([.. said], seen).Marks.Take(Math.Min(sight.Count, MostBoxes));
        LabelledMark[] marks = [.. passed.Select(mark => new LabelledMark(mark, kind.Wire()))];
        return marks.Length == 0 ? null : new LabelledMarks(marks);
    }

    private static ChatResponseFormat FormatOf(Type form) => ChatResponseFormat.ForJsonSchema(
        AIJsonUtilities.CreateJsonSchema(form, serializerOptions: FormWire.Options,
            inferenceOptions: new AIJsonSchemaCreateOptions
            {
                IncludeSchemaKeyword = true,
                TransformOptions = new AIJsonSchemaTransformOptions { RequireAllProperties = true }
            }),
        nameof(FirstSight));

    /// <summary>The same form with the boxes last, so what a person is told stands before them.</summary>
    private sealed record PlacedSight(int Count, FirstWho Who, FirstPlace Where, bool Sure, IReadOnlyList<Box> Boxes);

    /// <summary>What is in a box, and its four edges. One round an animal is left out.</summary>
    private sealed record Box(ListedKind Kind, int Left, int Top, int Right, int Bottom);
}
