using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Packs.Watch.Outside;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People.Comparing;
using Nagwag.Packs.Watch.Reading.People.Kinds;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;

namespace Nagwag.Packs.Watch.Reading.People.Places;

/// <summary>
/// What a model that gives places adds to the form: how each person holds themselves and where they are, and the other
/// things worth a closer look, last. All of it is read one by one and as far as it goes, so what is wrong costs itself
/// alone.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class PlacedForm
{
    /// <summary>The most other things that are read. No more than a few of them are ever drawn.</summary>
    private const int MostRead = 20;

    /// <summary>The form of a picture whose people are held against nobody.</summary>
    private static readonly ChatResponseFormat First = ChatResponseFormat.ForJsonSchema<Form<NewPerson>>(
        FormWire.Options);

    /// <summary>The form of one whose people are held against a list.</summary>
    private static readonly ChatResponseFormat Later = ChatResponseFormat.ForJsonSchema<Form<PlacedPerson>>(
        FormWire.Options);

    /// <summary>What the list of other things is called on the wire.</summary>
    public static string MarksName { get; } = WireNameOf(nameof(Form<NewPerson>.Marks));

    /// <summary>What the four numbers of a place are called there, in the order they are said.</summary>
    private static readonly string[] Edges =
    [
        WireNameOf(nameof(SaidPlace.Left)), WireNameOf(nameof(SaidPlace.Top)), WireNameOf(nameof(SaidPlace.Right)),
        WireNameOf(nameof(SaidPlace.Bottom))
    ];

    /// <summary>The parts of an entry that are read one by one here.</summary>
    private static readonly string[] ReadHere = [WireNameOf(nameof(NewPerson.Posture)), .. Edges];

    /// <summary>The form as a model is asked for it.</summary>
    /// <param name="compares">Whether a list goes along to hold the people against.</param>
    public static ChatResponseFormat FormatFor(bool compares) => compares ? Later : First;

    /// <summary>
    /// The list of people as it is without places and postures, and the place and the posture of each of them. One that
    /// is no such list is left as it is, for its own reader to refuse.
    /// </summary>
    public static (string? Persons, IReadOnlyList<(SaidPlace Place, PersonPosture Posture)> Placed) TakeOutPlaces(
        string? persons)
    {
        if (persons is null) return (null, []);

        using var list = JsonDocument.Parse(persons);
        if (list.RootElement.ValueKind is not JsonValueKind.Array) return (persons, []);

        try
        {
            return (ListParts.Write(list.RootElement.EnumerateArray(), ReadHere),
                [.. list.RootElement.EnumerateArray().Select(person => (PlaceOf(person), PostureOf(person)))]);
        }
        // For words that can't be written as bytes.
        catch (Exception failure) when (failure is InvalidOperationException or ArgumentException)
        {
            return (persons, []);
        }
    }

    /// <summary>
    /// The other things on this list, and after them the animals that stood among the people, but for one that is on it
    /// already.
    /// </summary>
    public static IReadOnlyList<SaidMark> ReadMarks(string? marks,
        IReadOnlyList<(string Name, JsonElement Said)> animals, PlaceScale seen)
    {
        var things = ReadThings(marks);
        var known = things.Where(thing => thing.Kind == MarkKind.Animal.Wire()).ToList();
        var more = animals.Select(animal => new SaidMark(MarkKind.Animal.Wire(), PlaceOf(animal.Said), animal.Name,
            MessageText.Format(MarkMessage.NotAPerson)));
        return [.. things, .. more.Where(animal => !known.Any(thing => AreOne(thing, animal)))];

        // One without a place of its own is taken for the one there is.
        bool AreOne(SaidMark thing, SaidMark animal) => AreaOf(animal) is not { } area ||
                                                        (AreaOf(thing) is { } other && Overlap.AreAlike(area, other));

        ViewArea? AreaOf(SaidMark said) =>
            seen.FindPlace(said.Place.Left, said.Place.Top, said.Place.Right, said.Place.Bottom);
    }

    /// <summary>The other things on this list, each as far as it can be read; none when it is no list.</summary>
    private static IReadOnlyList<SaidMark> ReadThings(string? marks)
    {
        if (marks is null) return [];

        using var list = JsonDocument.Parse(marks);
        return list.RootElement.ValueKind is JsonValueKind.Array
            ? [.. list.RootElement.EnumerateArray().Take(MostRead).Select(MarkOf)]
            : [];
    }

    /// <summary>One thing as it was said. Whatever in it can't be read is missing.</summary>
    private static SaidMark MarkOf(JsonElement mark) => new(FindWords(mark, nameof(SaidMark.Kind)), PlaceOf(mark),
        FindWords(mark, nameof(SaidMark.Name)), FindWords(mark, nameof(SaidMark.Why)));

    /// <summary>The four numbers beside a person or a thing, each missing when it is no whole number.</summary>
    public static SaidPlace PlaceOf(JsonElement placed)
    {
        var edges = Edges.Select(edge => FindNumber(placed, edge)).ToArray();
        return new SaidPlace(edges[0], edges[1], edges[2], edges[3]);
    }

    /// <summary>How somebody holds themselves; that it can't tell for anything but one of the form's choices.</summary>
    private static PersonPosture PostureOf(JsonElement person)
    {
        var said = FindWords(person, nameof(NewPerson.Posture));
        return Enum.GetValues<PersonPosture>().Where(posture => posture.Wire() == said)
            .DefaultIfEmpty(PersonPosture.CannotTell).First();
    }

    /// <summary>The words by this name, with nothing of origin; none when there are none that can be read.</summary>
    private static string? FindWords(JsonElement thing, string name)
    {
        if (thing.ValueKind is not JsonValueKind.Object || !thing.TryGetProperty(WireNameOf(name), out var words) ||
            words.ValueKind is not JsonValueKind.String)
            return null;

        try
        {
            return OriginWords.TakeOut(words.GetString()!);
        }
        // Half a letter is no word.
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>The whole number by this name; none when it is anything else.</summary>
    private static int? FindNumber(JsonElement placed, string name) =>
        placed.ValueKind is JsonValueKind.Object && placed.TryGetProperty(name, out var number) &&
        number.ValueKind is JsonValueKind.Number && number.TryGetInt32(out var pixels)
            ? pixels
            : null;

    /// <summary>What a property is called on the wire.</summary>
    private static string WireNameOf(string property) => JsonNamingPolicy.SnakeCaseLower.ConvertName(property);

    /// <summary>The whole form: a reading's own parts, the people, and then the other things.</summary>
    private sealed record Form<TPerson>(IReadOnlyList<SeenLine> Seen, IReadOnlyList<string> CannotTell,
        PeopleSeen People, bool WritingToYou, IReadOnlyList<TPerson> Persons, IReadOnlyList<Thing> Marks);

    /// <summary>Somebody in a picture that is held against no list: first what they are, and last where.</summary>
    private sealed record NewPerson(ListedKind Kind, PersonWord Word, PersonLooks Looks, PersonPosture Posture,
        int? Left, int? Top, int? Right, int? Bottom);

    /// <summary>Somebody in one that is.</summary>
    private sealed record PlacedPerson(ListedKind Kind, PersonWord Word, PersonLooks Looks, ListMatch Match,
        int? Like, PersonPosture Posture, int? Left, int? Top, int? Right, int? Bottom);

    /// <summary>Anything else worth a closer look, and where it is.</summary>
    private sealed record Thing(MarkKind Kind, string Name, string Why, int? Left, int? Top, int? Right, int? Bottom);
}
