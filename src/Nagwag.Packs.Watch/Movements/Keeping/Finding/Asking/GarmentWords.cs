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
        ["trousers", "pants", "jeans"]
    ];

    private static readonly Dictionary<string, string> Names = Alike
        .SelectMany(names => names.Select(name => (Name: name, Stands: names[0])))
        .ToDictionary(one => one.Name, one => one.Stands, StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether this word names one of these garments.</summary>
    public static bool Has(string word) => Names.ContainsKey(word);

    /// <summary>These words with one name for each garment, whatever it was called.</summary>
    public static IEnumerable<string> PutAlike(IReadOnlyList<string> words)
    {
        foreach (var (at, word) in words.Index())
        {
            var name = Names.GetValueOrDefault(word, word);
            // A "T-shirt" comes as two words.
            var next = at + 1 < words.Count ? Names.GetValueOrDefault(words[at + 1]) : null;
            if (next is Shirt && word.Equals("t", StringComparison.OrdinalIgnoreCase)) continue;

            yield return name;
        }
    }
}
