using System.Text;
using System.Text.Json;
using LouisAgent.Choices;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People.Comparing;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Places;

namespace Nagwag.Packs.Watch.Reading.People;

/// <summary>
/// A reading's form with each person of the picture beside it. The reading is held to all its own rules and to none
/// more, so whatever is wrong with the list costs the list alone.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class PeopleForm
{
    /// <summary>The most people a model is told it may list.</summary>
    public const int MostTold = 10;

    /// <summary>The most that are read. Whoever is listed after them gets no number.</summary>
    private const int MostRead = 20;

    /// <summary>The form of a picture whose people are held against nobody.</summary>
    private static readonly ChatResponseFormat First = ChatResponseFormat.ForJsonSchema<Form<NewPerson>>(
        FormWire.Options);

    /// <summary>The form of one whose people are held against a list.</summary>
    private static readonly ChatResponseFormat Later = ChatResponseFormat.ForJsonSchema<Form<ComparedPerson>>(
        FormWire.Options);

    /// <summary>What the list is called on the wire.</summary>
    private static readonly string ListName =
        JsonNamingPolicy.SnakeCaseLower.ConvertName(nameof(Form<NewPerson>.Persons));

    /// <summary>The form as a model is asked for it.</summary>
    /// <param name="compares">Whether a list goes along to hold the people against.</param>
    public static ChatResponseFormat FormatFor(bool compares) => compares ? Later : First;

    /// <summary>What this answer says of the one picture that was sent.</summary>
    /// <param name="answer">What the model said.</param>
    /// <param name="compares">Whether a list went along.</param>
    /// <param name="limits">What the reading is held to.</param>
    /// <param name="seen">How the model counted places in it, when it was asked for them; none when it wasn't.</param>
    public static LookReading Read(string answer, bool compares, ReadingLimits limits, PlaceScale? seen = null)
    {
        var (rest, list, marks) = Split(answer, seen is not null);
        IReadOnlyList<SaidPlace> places = [];
        // Taken out first, so a wrong place never costs the person who stands there.
        if (seen is not null) (list, places) = PlacedForm.TakeOutPlaces(list);

        IReadOnlyList<DescribedPerson> persons = compares
            ? [.. ReadList<ComparedPerson>(list).Select(person => person.Describe())]
            : [.. ReadList<NewPerson>(list).Select(person => new DescribedPerson(person.Word, person.Looks, null))];
        persons = [.. persons.Take(MostRead)];
        var reading = ReadingForm.Read(rest, pictures: 1, limits);
        var counted = reading.People switch
        {
            PeopleSeen.MoreThanOne => 2,
            PeopleSeen.One => 1,
            _ => 0
        };
        return new LookReading(reading, persons)
        {
            Marks = seen is null
                ? null
                : MarkCheck.Check([.. persons.Select(MarkOf), .. PlacedForm.ReadMarks(marks)], seen,
                    notListed: Math.Max(0, counted - persons.Count))
        };

        SaidMark MarkOf(DescribedPerson person, int at) => new(person.Word.Wire(), places[at], PersonAt: at);
    }

    /// <summary>
    /// What an answer that ran out of room says. One that got as far as its marks has everybody listed, and one that
    /// got as far as its people has the whole reading and nobody listed; any other is a failure.
    /// </summary>
    public static LookReading ReadCut(string answer, bool compares, ReadingLimits limits, PlaceScale? seen = null)
    {
        if (seen is not null && FindBefore(PlacedForm.MarksName, answer) is { } beforeMarks)
            return Read(beforeMarks, compares, limits, seen);

        var reading = FindBefore(ListName, answer) ?? throw new ReadingFailedException(ReadingFailure.CutShort);
        return Read(reading, compares, limits, seen);
    }

    /// <summary>All that stands before this list, closed as a form of its own; none when it was never begun.</summary>
    private static string? FindBefore(string list, string answer)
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
    /// The answer without its lists, as a reading alone would be, and those lists. One that is broken in a list loses
    /// that one and what follows. Any other that can't be taken apart is left whole, and is refused as a reading.
    /// </summary>
    /// <param name="answer">What the model said.</param>
    /// <param name="hasMarks">Whether it was asked for marks. If not, a list of them belongs to no form.</param>
    private static (string Reading, string? List, string? Marks) Split(string answer, bool hasMarks)
    {
        try
        {
            using var whole = JsonDocument.Parse(answer);
            using var rest = new MemoryStream();
            using (var writer = new Utf8JsonWriter(rest))
            {
                writer.WriteStartObject();
                foreach (var part in whole.RootElement.EnumerateObject().Where(part => !IsList(part.Name)))
                    part.WriteTo(writer);
                writer.WriteEndObject();
            }

            return (Encoding.UTF8.GetString(rest.ToArray()), Find(whole, ListName),
                hasMarks ? Find(whole, PlacedForm.MarksName) : null);
        }
        catch (JsonException)
        {
            return hasMarks && FindBefore(PlacedForm.MarksName, answer) is { } beforeMarks
                ? Split(beforeMarks, hasMarks: false)
                : (FindBefore(ListName, answer) ?? answer, null, null);
        }
        // For one that is no object, and for words that can't be written as bytes.
        catch (Exception failure) when (failure is InvalidOperationException or ArgumentException)
        {
            return (answer, null, null);
        }

        bool IsList(string name) => name == ListName || (hasMarks && name == PlacedForm.MarksName);
    }

    /// <summary>One list of a whole answer, as it was written; none when it isn't there.</summary>
    private static string? Find(JsonDocument whole, string list) =>
        whole.RootElement.TryGetProperty(list, out var found) ? found.GetRawText() : null;

    /// <summary>The people on this list; none when it isn't there, or anything in it is wrong.</summary>
    private static IReadOnlyList<TPerson> ReadList<TPerson>(string? list)
        where TPerson : class
    {
        if (list is null) return [];

        try
        {
            var persons = JsonSerializer.Deserialize<List<TPerson?>>(list, FormWire.Options);
            // .NET adds up "man, woman" to a third word, so what was read has to say just what was written.
            using var written = JsonDocument.Parse(list);
            var read = JsonSerializer.SerializeToElement(persons, FormWire.Options);
            return JsonElement.DeepEquals(read, written.RootElement) && persons is not null && !persons.Contains(null)
                ? [.. persons.OfType<TPerson>()]
                : [];
        }
        catch (Exception failure) when (failure is JsonException or InvalidOperationException or ArgumentException)
        {
            return [];
        }
    }

    /// <summary>The whole form: a reading's own parts first, and then the people.</summary>
    private sealed record Form<TPerson>(IReadOnlyList<SeenLine> Seen, IReadOnlyList<string> CannotTell,
        PeopleSeen People, bool WritingToYou, IReadOnlyList<TPerson> Persons);

    /// <summary>Somebody in a picture that is held against no list, so nobody is asked whom they look like.</summary>
    private sealed record NewPerson(PersonWord Word, PersonLooks Looks);
}
