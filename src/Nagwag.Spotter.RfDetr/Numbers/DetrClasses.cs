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

    /// <summary>The things, of which the vehicles have an airplane and a train between them.</summary>
    private static readonly Dictionary<int, ThingKind> Things = new()
    {
        [AnyVehicle] = ThingKind.Bicycle,
        [3] = ThingKind.Car,
        [4] = ThingKind.Motorcycle,
        [6] = ThingKind.Bus,
        [8] = ThingKind.Truck,
        [15] = ThingKind.Bench,
        [27] = ThingKind.Backpack,
        [28] = ThingKind.Umbrella,
        [31] = ThingKind.Handbag,
        [33] = ThingKind.Suitcase,
        [39] = ThingKind.BaseballBat,
        [44] = ThingKind.Bottle,
        [49] = ThingKind.Knife,
        [62] = ThingKind.Chair,
        [64] = ThingKind.PottedPlant,
        [72] = ThingKind.Tv,
        [73] = ThingKind.Laptop,
        [77] = ThingKind.CellPhone
    };

    /// <summary>
    /// What a box of this class is drawn round, or nothing when it gets none, as every thing but a vehicle.
    /// </summary>
    public static SpottedKind? KindOf(int number) => number switch
    {
        Person => SpottedKind.Person,
        >= FirstAnimal and <= LastAnimal => SpottedKind.Animal,
        _ when ThingOf(number)?.IsVehicle() is true => SpottedKind.Vehicle,
        _ => null
    };

    /// <summary>The thing of this class, or nothing when it is no thing's or one we don't use.</summary>
    public static ThingKind? ThingOf(int number) => Things.TryGetValue(number, out var thing) ? thing : null;

    /// <summary>The maker's word for a vehicle of this class, and blank for any other class.</summary>
    public static string NameOf(int number) => ThingOf(number) is { } thing && thing.IsVehicle() ? thing.Wire() : "";

    /// <summary>The animal's own name, or nothing when this class is no animal's.</summary>
    public static AnimalKind? AnimalOf(int number) =>
        KindOf(number) is SpottedKind.Animal ? Animals[number - FirstAnimal] : null;
}
