using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Cli.Messages.Keeping.Events;
using Nagwag.Bench.Cli.Messages.Keeping.Events.Holes;
using Nagwag.Bench.Cli.Messages.Keeping.Events.Holes.Coming;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Bench.Cli.Photos.Keeping.Telling;

/// <summary>
/// Everybody who came in an event, each once with when they were seen, so that a long event leaves out nobody.
/// </summary>
internal static class EverybodyWords
{
    /// <summary>How many different things somebody did are told, since the event can be read itself.</summary>
    private const int MostDone = 2;

    /// <summary>The choices that say nothing of what somebody wears.</summary>
    private static readonly string[] SaysNothing =
        [ClothingColour.CannotTell.Wire(), ClothingKind.CannotTell.Wire(), ClothingKind.Other.Wire()];

    /// <summary>They in one line, the first who came first; none when no reading shows anybody.</summary>
    /// <param name="photos">The event's photos.</param>
    /// <param name="tellTime">Writes a time as the person reads times.</param>
    public static string? Tell(IReadOnlyList<KeptPhoto> photos, Func<DateTimeOffset, string> tellTime)
    {
        var people = photos.SelectMany(photo => ListOn(photo).Select(person => (Person: person, At: photo.TakenAt)))
            .GroupBy(seen => NameOf(seen.Person))
            .Select(one => (Who: Describe([.. one.Select(seen => seen.Person)]), From: one.Min(seen => seen.At),
                To: one.Max(seen => seen.At)))
            .OrderBy(one => one.From).ToList();
        if (people.Count == 0) return null;

        var all = new EverybodyHoles(people.Count, string.Join("; ", people.Select(one => TellOne(one.Who,
            tellTime(one.From), tellTime(one.To)))));
        return MessageText.Format(EventWordsText.Everybody, all);
    }

    /// <summary>Everybody by what they are and wear alone, such as "a man in a red jacket", the first first.</summary>
    public static IEnumerable<string> NameAll(IReadOnlyList<KeptPhoto> photos) =>
        photos.OrderBy(photo => photo.TakenAt).SelectMany(ListOn).GroupBy(NameOf).Select(one => NameShortly([.. one]))
            .Distinct();

    private static string NameShortly(IReadOnlyList<KeptPerson> seen)
    {
        // A man on one photo and only a person on the next is a man.
        var kind = seen.Select(person => person.Kind).FirstOrDefault(kind => kind != PersonWord.Person.Wire());
        var who = BriefWords.AddArticle(kind ?? PersonWord.Person.Wire());
        var clothes = string.Join(' ', seen.Select(ListClothes).MaxBy(words => words.Count) ?? []);
        // A colour alone takes no article: "in blue".
        var hasGarment = seen.Any(person => person.Clothing.Length > 0 &&
                                            clothes.EndsWith(person.Clothing, StringComparison.Ordinal));
        var clothed = new ClothedHoles(who, hasGarment ? BriefWords.AddArticle(clothes) : clothes);
        if (clothes.Length > 0) who = MessageText.Format(EventWordsText.Clothed, clothed);
        var maybe = new JustWordsHoles(who);
        return seen.All(person => person.MayBeAnimal) ? MessageText.Format(EventWordsText.MaybeOne, maybe) : who;
    }

    private static string TellOne(string who, string from, string to)
    {
        var came = new CameHoles(who, from, to);
        return MessageText.Format(EventWordsText.Came, came);
    }

    /// <summary>The people of a photo by its newest whole reading, so one who was read twice isn't two.</summary>
    private static IReadOnlyList<KeptPerson> ListOn(KeptPhoto photo) =>
        photo.Readings.LastOrDefault(reading => reading.Story is not null)?.Story?.Persons ?? [];

    /// <summary>
    /// What tells one from another: the chat's own name for them, which holds within an event, and else their looks.
    /// </summary>
    private static string NameOf(KeptPerson person) =>
        person.Name ?? string.Join(' ', [person.Kind, .. ListClothes(person)]);

    /// <summary>What they are, what they wear where any photo showed it, and what they did.</summary>
    private static string Describe(IReadOnlyList<KeptPerson> seen)
    {
        var clothes = seen.Select(ListClothes).MaxBy(words => words.Count) ?? [];
        var done = seen.Select(person => person.Does).Where(does => does.Length > 0).Distinct().Take(MostDone);
        string[] all = [seen[0].Kind, string.Join(' ', clothes), .. done];
        return string.Join(", ", all.Where(words => words.Length > 0));
    }

    /// <summary>The colour and the garment, as far as either could be told.</summary>
    private static IReadOnlyList<string> ListClothes(KeptPerson person) =>
        [.. new[] { person.Colour, person.Clothing }.Where(word => word.Length > 0 && !SaysNothing.Contains(word))];
}
