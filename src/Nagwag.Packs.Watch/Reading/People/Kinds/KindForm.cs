using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Messages.Marks;

namespace Nagwag.Packs.Watch.Reading.People.Kinds;

/// <summary>
/// Takes the animals out of a list of people. Only one that is surely an animal goes: whatever may be a person stays
/// on the list as somebody.
/// </summary>
internal static class KindForm
{
    /// <summary>What an entry's kind is called on the wire.</summary>
    public static string KindName { get; } = NameOnWire(nameof(SaidMark.Kind));

    /// <summary>The words that only a person is called.</summary>
    private static readonly string[] PersonsWords =
        [PersonWord.Man.Wire(), PersonWord.Woman.Wire(), PersonWord.Child.Wire()];

    /// <summary>
    /// The list without its animals and without the kinds, and those animals. One that is no list is left as it is, for
    /// its own reader to refuse.
    /// </summary>
    /// <param name="list">The people as the model wrote them; none when it wrote none.</param>
    /// <param name="trustsAnimals">Whether an animal is believed at all. If not, each may be a person.</param>
    public static SortedPeople Sort(string? list, bool trustsAnimals)
    {
        if (list is null) return new SortedPeople(null, [], []);

        using var whole = JsonDocument.Parse(list);
        if (whole.RootElement.ValueKind is not JsonValueKind.Array) return new SortedPeople(list, [], []);

        try
        {
            var entries = whole.RootElement.EnumerateArray()
                .Select(entry => (Entry: entry, Kind: Judge(entry, trustsAnimals))).ToList();
            var people = entries.Where(one => !IsAnimal(one.Kind)).ToList();
            return new SortedPeople(ListParts.Write(people.Select(one => one.Entry), [KindName]),
                [.. people.Select(one => one.Kind is ListedKind.CannotTell)],
                [.. entries.Where(one => IsAnimal(one.Kind)).Select(one => (NameOf(one.Kind), one.Entry.Clone()))]);
        }
        // For words that can't be written as bytes.
        catch (Exception failure) when (failure is InvalidOperationException or ArgumentException)
        {
            return new SortedPeople(list, [], []);
        }
    }

    /// <summary>Whether this entry says it is an animal.</summary>
    public static bool SaysAnimal(JsonElement entry) => IsAnimal(ReadKind(entry));

    /// <summary>
    /// What this entry is. An animal that is also called a man, or that wears something, may be a person.
    /// </summary>
    private static ListedKind Judge(JsonElement entry, bool trustsAnimals)
    {
        var kind = ReadKind(entry);
        return IsAnimal(kind) && (!trustsAnimals || SeemsAPerson(entry)) ? ListedKind.CannotTell : kind;
    }

    /// <summary>
    /// The kind as it was written. One that was left out is a person, as every entry was before kinds were asked for,
    /// and any other word leaves it open.
    /// </summary>
    private static ListedKind ReadKind(JsonElement entry)
    {
        if (entry.ValueKind is not JsonValueKind.Object || !entry.TryGetProperty(KindName, out var said))
            return ListedKind.Person;

        return Enum.GetValues<ListedKind>().Cast<ListedKind?>().FirstOrDefault(kind =>
            said.ValueKind is JsonValueKind.String && said.ValueEquals(kind!.Value.Wire())) ?? ListedKind.CannotTell;
    }

    /// <summary>Whether what else is said of an animal is what only a person has.</summary>
    private static bool SeemsAPerson(JsonElement entry)
    {
        if (entry.TryGetProperty(NameOnWire(nameof(DescribedPerson.Word)), out var word) &&
            PersonsWords.Any(one => IsWord(word, one)))
            return true;

        return entry.TryGetProperty(NameOnWire(nameof(DescribedPerson.Looks)), out var looks) &&
               looks.ValueKind is JsonValueKind.Object && ClothesSaid.IsDressed(looks);
    }

    /// <summary>Whether this is just that word.</summary>
    private static bool IsWord(JsonElement said, string word) =>
        said.ValueKind is JsonValueKind.String && said.ValueEquals(word);

    /// <summary>Whether this kind is an animal.</summary>
    private static bool IsAnimal(ListedKind kind) => kind is ListedKind.Cat or ListedKind.Dog or ListedKind.OtherAnimal;

    /// <summary>What an animal is called.</summary>
    private static string NameOf(ListedKind kind) =>
        kind is ListedKind.OtherAnimal ? MessageText.Format(MarkMessage.AnAnimal) : kind.Wire();

    /// <summary>What a property is called on the wire.</summary>
    private static string NameOnWire(string property) => JsonNamingPolicy.SnakeCaseLower.ConvertName(property);
}
