namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Asking;

/// <summary>
/// The everyday names of one garment, which find each other: who asks for a blue top means the blue shirt too. What an
/// AI reads as a jacket on one photo may be a hoodie on the next.
/// </summary>
internal static class GarmentWords
{
    private const string Shirt = "shirt";

    /// <summary>The names that go for one garment. The first stands for all of them.</summary>
    private static readonly string[][] Alike =
    [
        [Shirt, "shirts", "tshirt", "tshirts", "tee", "tees", "top", "tops", "blouse", "blouses"],
        [
            "jacket", "jackets", "coat", "coats", "hoodie", "hoodies", "jersey", "jerseys", "jumper", "jumpers",
            "sweater", "sweaters"
        ],
        ["dress", "dresses"],
        ["trousers", "pants", "jeans"]
    ];

    private static readonly Dictionary<string, string> Names = Alike
        .SelectMany(names => names.Select(name => (Name: name, Stands: names[0])))
        .ToDictionary(one => one.Name, one => one.Stands, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// What covers the upper body, which a model calls a top on one photo and a dress or a jumper on the next.
    /// </summary>
    private static readonly string[] Upper =
        [.. Alike[0], "dress", "dresses", "jersey", "jerseys", "jumper", "jumpers", "sweater", "sweaters"];

    /// <summary>The same as an event has them, where a jumper is a hoodie.</summary>
    private static readonly string[] UpperAsKept = [.. Upper, "hoodie", "hoodies"];

    /// <summary>Whether this word is among the words of a kept event, by any name the garment goes by.</summary>
    /// <param name="asked">The word as it was asked for.</param>
    /// <param name="kept">The words of the event.</param>
    public static bool IsAmong(string asked, IReadOnlyCollection<string> kept) => Has(asked, Upper) &&
        kept.Any(word => Has(word, UpperAsKept));

    /// <summary>The garments among these words that only fit by another name than they were asked for.</summary>
    public static IEnumerable<string> ListByOtherNames(IReadOnlyCollection<string> asked, IEnumerable<string> kept)
    {
        List<string> wanted = [.. asked.Where(word => Has(word, Upper))];
        if (wanted.Count == 0) return [];

        var names = PutAlike(asked).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return kept.Where(word => Has(word, UpperAsKept) && !names.Contains(Names.GetValueOrDefault(word, word)));
    }

    /// <summary>Whether this word names one of these garments.</summary>
    public static bool Has(string word) => Names.ContainsKey(word);

    private static bool Has(string word, string[] names) => names.Contains(word, StringComparer.OrdinalIgnoreCase);

    /// <summary>These words with one name for each garment, whatever it was called.</summary>
    public static IEnumerable<string> PutAlike(IEnumerable<string> words) =>
        words.Select(word => Names.GetValueOrDefault(word, word));

    /// <summary>These words with a "T-shirt", which comes as two, as one.</summary>
    public static IReadOnlyList<string> JoinTShirt(IReadOnlyList<string> words) =>
    [
        .. words.Where((word, at) => !word.Equals("t", StringComparison.OrdinalIgnoreCase) ||
                                     at + 1 == words.Count || Names.GetValueOrDefault(words[at + 1]) is not Shirt)
    ];
}
