using LouisAgent.Choices;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Spotter.RfDetr.Numbers;

/// <summary>The classes of the model that we use, of its ninety-one, numbered as in its maker's list.</summary>
internal static class DetrClasses
{
    /// <summary>How many classes a row of scores has.</summary>
    public const int Count = 91;

    public const int Person = 1;

    /// <summary>The first of the vehicles, which a search for the best of them begins with.</summary>
    public const int AnyVehicle = 2;

    /// <summary>Bird, cat, dog, horse, sheep, cow, elephant, bear, zebra and giraffe run from here to there.</summary>
    private const int FirstAnimal = 16;

    private const int LastAnimal = 25;

    /// <summary>The animals, in the order of their classes.</summary>
    private static readonly AnimalKind[] Animals =
    [
        AnimalKind.Bird, AnimalKind.Cat, AnimalKind.Dog, AnimalKind.Horse, AnimalKind.Sheep, AnimalKind.Cow,
        AnimalKind.Elephant, AnimalKind.Bear, AnimalKind.Zebra, AnimalKind.Giraffe
    ];

    /// <summary>Bicycle, car, motorcycle, bus and truck. Between them are an airplane and a train.</summary>
    private static readonly Dictionary<int, ThingKind> Vehicles = new()
    {
        [AnyVehicle] = ThingKind.Bicycle,
        [3] = ThingKind.Car,
        [4] = ThingKind.Motorcycle,
        [6] = ThingKind.Bus,
        [8] = ThingKind.Truck
    };

    /// <summary>What a box of this class is drawn round, or nothing when we don't use the class.</summary>
    public static SpottedKind? KindOf(int number) => number switch
    {
        Person => SpottedKind.Person,
        >= FirstAnimal and <= LastAnimal => SpottedKind.Animal,
        _ when Vehicles.ContainsKey(number) => SpottedKind.Vehicle,
        _ => null
    };

    /// <summary>The maker's word for a vehicle of this class, and blank for any other class.</summary>
    public static string NameOf(int number) => Vehicles.TryGetValue(number, out var vehicle) ? vehicle.Wire() : "";

    /// <summary>The animal's own name, or nothing when this class is no animal's.</summary>
    public static AnimalKind? AnimalOf(int number) =>
        KindOf(number) is SpottedKind.Animal ? Animals[number - FirstAnimal] : null;
}
