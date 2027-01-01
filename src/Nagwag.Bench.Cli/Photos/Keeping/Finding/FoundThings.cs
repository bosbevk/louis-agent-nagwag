using LouisAgent.Choices;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Bench.Cli.Photos.Keeping.Finding;

/// <summary>
/// The vehicles and animals on a kept photo by the finder's words, to look for some in. A model calls one car a silver
/// car, a black sedan and a silver sedan, where the finder says "car" each time.
/// </summary>
internal static class FoundThings
{
    private static readonly string[] Vehicles = [.. Enum.GetValues<ThingKind>().Select(kind => kind.Wire())];
    private static readonly string[] Animals = [.. Enum.GetValues<AnimalKind>().Select(kind => kind.Wire())];

    /// <summary>A model's names for what the finder calls otherwise.</summary>
    private static readonly Dictionary<string, string> Others = new(StringComparer.OrdinalIgnoreCase)
    {
        ["coupe"] = ThingKind.Car.Wire(),
        ["hatchback"] = ThingKind.Car.Wire(),
        ["sedan"] = ThingKind.Car.Wire(),
        ["suv"] = ThingKind.Car.Wire(),
        ["bakkie"] = ThingKind.Truck.Wire(),
        ["lorry"] = ThingKind.Truck.Wire(),
        ["pickup"] = ThingKind.Truck.Wire(),
        ["motorbike"] = ThingKind.Motorcycle.Wire()
    };

    /// <summary>A piece for each, in the finder's word and in the model's where both are of one thing.</summary>
    public static IEnumerable<string> ListOn(KeptPhoto photo) =>
    [
        .. List(photo, SpottedKind.Vehicle.Wire(), Vehicles,
            photo.FoundVehicles?.Where(find => find.Sure >= PhotoFind.LeastVehicleScore)),
        .. List(photo, SpottedKind.Animal.Wire(), Animals, photo.Found)
    ];

    /// <summary>The finder's word alone for each of them, such as "car".</summary>
    public static IEnumerable<string> NameOn(KeptPhoto photo) => ListOn(photo).Select(words => words.Split(' ')[0]);

    /// <summary>
    /// The model's words of each vehicle on a photo in which the finder looked for vehicles and has none for sure.
    /// </summary>
    public static IEnumerable<string> ListMadeUp(KeptPhoto photo) =>
        photo.FoundVehicles?.Any(find => find.Sure >= PhotoFind.LeastVehicleScore) is not false
            ? []
            : photo.Readings.SelectMany(reading => reading.Story?.Others ?? [])
                .Where(other => other.Kind == SpottedKind.Vehicle.Wire())
                .Select(other => other.ToWords().ReplaceLineEndings("; ").Trim());

    private static IEnumerable<string> List(KeptPhoto photo, string group, string[] kinds,
        IEnumerable<KeptFind>? finds)
    {
        var found = finds?.Select(find => find.Kind).Where(kind => kind == group || kinds.Contains(kind)).ToHashSet();
        // Where the finder looked in vain the model may have made it up, so its sedan is no car then.
        var told = photo.Readings.SelectMany(reading => reading.Story?.Others ?? [])
            .Select(other => (Kind: KindOf($"{other.Kind} {other.Name}", kinds), Words: other.ToWords()))
            .Where(one => one.Kind is not null && (found is null || found.Contains(one.Kind))).ToList();
        var untold = (found ?? []).Where(kind => !told.Exists(one => one.Kind == kind));
        return told.Select(one => Join([one.Kind, group, .. one.Words.Split(' ')]))
            .Concat(untold.Select(kind => Join(kind, group)));
    }

    /// <summary>The words as one text, each once.</summary>
    private static string Join(params IEnumerable<string?> words) =>
        string.Join(' ', words.Where(word => !string.IsNullOrEmpty(word)).Distinct());

    /// <summary>What the finder would call a thing of this name; none when the name doesn't tell.</summary>
    private static string? KindOf(string name, string[] kinds) =>
        name.Split(' ').Select(word => Others.GetValueOrDefault(word, word.ToLowerInvariant()))
            .LastOrDefault(kinds.Contains);
}
