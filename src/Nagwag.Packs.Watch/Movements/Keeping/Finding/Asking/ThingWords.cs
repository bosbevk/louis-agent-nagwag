using LouisAgent.Choices;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Asking;

/// <summary>
/// The vehicles and animals the finder knows, each by one word: who asks for "cars" means every car.
/// </summary>
public static class ThingWords
{
    private static readonly HashSet<string> Kinds = new(ListKinds(), StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, string> Names = ListKinds()
        .SelectMany(kind => new[] { (Name: $"{kind}s", Stands: kind), (Name: $"{kind}es", Stands: kind) })
        .Append((Name: "motorbike", Stands: ThingKind.Motorcycle.Wire()))
        .Append((Name: "motorbikes", Stands: ThingKind.Motorcycle.Wire()))
        .ToDictionary(one => one.Name, one => one.Stands, StringComparer.OrdinalIgnoreCase);

    /// <summary>The one word that stands for this one; the word itself when it is none of them.</summary>
    public static string NameOf(string word) => Names.GetValueOrDefault(word, word);

    /// <summary>The vehicles and animals among these words, each once and by its one word.</summary>
    public static IReadOnlyList<string> ListIn(IEnumerable<string> words) =>
        [.. words.Select(NameOf).Where(Kinds.Contains).Distinct(StringComparer.OrdinalIgnoreCase)];

    private static IEnumerable<string> ListKinds() =>
    [
        .. Enum.GetValues<ThingKind>().Select(kind => kind.Wire()),
        .. Enum.GetValues<AnimalKind>().Select(kind => kind.Wire()),
        SpottedKind.Vehicle.Wire(), SpottedKind.Animal.Wire()
    ];
}
