using LouisAgent.Choices;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Asking;

/// <summary>
/// The words somebody asked for, put as a kept event has them: a "guy" is a man there, and what only joins words is
/// in none of them.
/// </summary>
internal static class AskedWords
{
    private static readonly string Man = PersonWord.Man.Wire();
    private static readonly string Woman = PersonWord.Woman.Wire();
    private static readonly string Child = PersonWord.Child.Wire();
    private static readonly string Person = PersonWord.Person.Wire();

    /// <summary>Every word for somebody that an event has.</summary>
    private static readonly string[] Kinds = [.. Enum.GetValues<PersonWord>().Select(word => word.Wire())];

    private static readonly string[] Animals = [.. Enum.GetValues<AnimalKind>().Select(kind => kind.Wire())];

    private static readonly string[] Colours =
    [
        .. Enum.GetValues<ClothingColour>().Except([ClothingColour.Mixed, ClothingColour.CannotTell])
            .Select(colour => colour.Wire())
    ];

    private static readonly string[] Garments =
    [
        .. Enum.GetValues<ClothingKind>().Except([ClothingKind.Other, ClothingKind.CannotTell])
            .Select(garment => garment.Wire())
    ];

    /// <summary>What people say for what an event calls otherwise.</summary>
    private static readonly Dictionary<string, string> Others = new(StringComparer.OrdinalIgnoreCase)
    {
        ["bloke"] = Man,
        ["dude"] = Man,
        ["gentleman"] = Man,
        ["guy"] = Man,
        ["guys"] = Man,
        ["male"] = Man,
        ["men"] = Man,
        ["female"] = Woman,
        ["ladies"] = Woman,
        ["lady"] = Woman,
        ["women"] = Woman,
        ["boy"] = Child,
        ["boys"] = Child,
        ["children"] = Child,
        ["girl"] = Child,
        ["girls"] = Child,
        ["kid"] = Child,
        ["kids"] = Child,
        ["gray"] = ClothingColour.Grey.Wire()
    };

    /// <summary>Words that say nothing of what was seen, or that it was anybody at all.</summary>
    private static readonly HashSet<string> Empty = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "all", "an", "and", "any", "anybody", "anyone", "dressed", "has", "her", "his", "image", "images", "in",
        "of", "on", "one", "people", "person", "persons", "photo", "photos", "pic", "pics", "picture", "pictures",
        "somebody", "someone", "that", "the", "their", "wearing", "wears", "who", "with"
    };

    /// <summary>
    /// What to look for, each entry in an event's own words. Who it was goes along with what they wore, or "man" beside
    /// "blue shirt" would find every man.
    /// </summary>
    public static IReadOnlyList<string> Read(IEnumerable<IReadOnlyList<string>> entries)
    {
        List<string[]> asked = [.. entries.SelectMany(ReadOne)];
        var who = asked.Where(words => words.All(Kinds.Contains)).SelectMany(words => words).Distinct().ToList();
        if (who.Count == 0 || !asked.Exists(SaysClothes)) return Write(asked);

        // With a man and a woman both asked for, the clothes alone find either.
        var before = who.Count == 1 ? who : [];
        return Write(asked.Where(words => !words.All(Kinds.Contains)).Select(words =>
            SaysClothes(words) && !words.Any(Kinds.Contains) ? [.. before, .. words] : words));
    }

    /// <summary>
    /// The same asked for more loosely, the nearest first: any animal for one that is named, the clothes whoever wore
    /// them, and then only their colour.
    /// </summary>
    public static IEnumerable<IReadOnlyList<string>> Loosen(IReadOnlyList<string> asked)
    {
        // The finder may call one dog a cat. Its own two words are looked for, so the answer says which kind was kept.
        if (ThingWords.ListIn(asked.SelectMany(entry => entry.Split(' '))).Any(Animals.Contains))
            yield return [.. Animals.Select(kind => $"{kind} {SpottedKind.Animal.Wire()}")];

        var before = asked;
        foreach (var keeps in new Func<string, bool>[] { word => !Kinds.Contains(word), Colours.Contains })
        {
            var looser = Write(asked.Select(entry => entry.Split(' ').Where(keeps).ToArray()));
            if (looser.Count == 0 || looser.SequenceEqual(before)) continue;

            yield return before = looser;
        }
    }

    /// <summary>Whether this entry says nothing but who somebody is and what they wear.</summary>
    public static bool SaysLooksAlone(string entry) =>
        entry.Split(' ').All(word => Kinds.Contains(word) || SaysClothes([word]));

    /// <summary>
    /// The words to hold against somebody of these kinds. Of one who was only ever called a person nobody knows if it
    /// is a man or a woman, so beside clothes that word is left out.
    /// </summary>
    public static IReadOnlyList<string> LeaveOutUnknownKind(IReadOnlyList<string> asked,
        IReadOnlyCollection<string> kinds) => kinds.All(Person.Equals) && SaysClothes([.. asked])
        ? [.. asked.Where(word => !Kinds.Contains(word))]
        : asked;

    /// <summary>One entry; several when it asks for anybody, whatever they were called.</summary>
    private static IEnumerable<string[]> ReadOne(IReadOnlyList<string> words)
    {
        string[] said = [.. words.Where(word => !Empty.Contains(word)).Select(NameAsKept)];
        return said.Length > 0 ? [said] : Kinds.Select(kind => new[] { kind });
    }

    private static string NameAsKept(string word) => Others.GetValueOrDefault(word, word.ToLowerInvariant());

    private static bool SaysClothes(string[] words) =>
        words.Any(word => Colours.Contains(word) || Garments.Contains(word) || GarmentWords.Has(word));

    private static IReadOnlyList<string> Write(IEnumerable<string[]> entries) =>
        [.. entries.Where(words => words.Length > 0).Select(words => string.Join(' ', words)).Distinct()];
}
