using LouisAgent.Choices;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Asking;

/// <summary>
/// The vehicles and animals the finder knows, each by one word: who asks for "cars" means every car.
/// </summary>
internal static class ThingWords
{
    private static readonly Dictionary<string, string> Names = ListKinds()
        .SelectMany(kind => new[] { (Name: $"{kind}s", Stands: kind), (Name: $"{kind}es", Stands: kind) })
        .Append((Name: "motorbike", Stands: ThingKind.Motorcycle.Wire()))
        .Append((Name: "motorbikes", Stands: ThingKind.Motorcycle.Wire()))
        .ToDictionary(one => one.Name, one => one.Stands, StringComparer.OrdinalIgnoreCase);

    /// <summary>The one word that stands for this one; the word itself when it is none of them.</summary>
    public static string NameOf(string word) => Names.GetValueOrDefault(word, word);

    private static IEnumerable<string> ListKinds() =>
    [
        .. Enum.GetValues<ThingKind>().Select(kind => kind.Wire()),
        .. Enum.GetValues<AnimalKind>().Select(kind => kind.Wire()),
        SpottedKind.Vehicle.Wire(), SpottedKind.Animal.Wire()
    ];
}
