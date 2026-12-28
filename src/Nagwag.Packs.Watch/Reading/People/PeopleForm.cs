using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People.Looks;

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
    private static readonly ChatResponseFormat Later = ChatResponseFormat.ForJsonSchema<Form<DescribedPerson>>(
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
    public static LookReading Read(string answer, bool compares, ReadingLimits limits)
    {
        var (rest, list) = Split(answer);
        IReadOnlyList<DescribedPerson> persons = compares
            ? ReadList<DescribedPerson>(list)
            : [.. ReadList<NewPerson>(list).Select(person => new DescribedPerson(person.Word, person.Looks, null))];
        return new LookReading(ReadingForm.Read(rest, pictures: 1, limits), [.. persons.Take(MostRead)]);
    }

    /// <summary>
    /// The answer without its list, as a reading alone would be, and that list. An answer that can't be taken apart is
    /// left whole, and is refused as a reading.
    /// </summary>
    private static (string Reading, string? List) Split(string answer)
    {
        try
        {
            using var whole = JsonDocument.Parse(answer);
            using var rest = new MemoryStream();
            using (var writer = new Utf8JsonWriter(rest))
            {
                writer.WriteStartObject();
                foreach (var part in whole.RootElement.EnumerateObject().Where(part => part.Name != ListName))
                    part.WriteTo(writer);
                writer.WriteEndObject();
            }

            var list = whole.RootElement.TryGetProperty(ListName, out var found) ? found.GetRawText() : null;
            return (Encoding.UTF8.GetString(rest.ToArray()), list);
        }
        // The other two are for one that is no object, and for words that can't be written as bytes.
        catch (Exception failure) when (failure is JsonException or InvalidOperationException or ArgumentException)
        {
            return (answer, null);
        }
    }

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
