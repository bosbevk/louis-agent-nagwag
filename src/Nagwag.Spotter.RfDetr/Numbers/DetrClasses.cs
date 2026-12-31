using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Spotter.RfDetr.Numbers;

/// <summary>The classes of the model that we use, of its ninety-one, numbered as in its maker's list.</summary>
internal static class DetrClasses
{
    /// <summary>How many classes a row of scores has.</summary>
    public const int Count = 91;

    public const int Person = 1;

    /// <summary>Bird, cat, dog, horse, sheep, cow, elephant, bear, zebra and giraffe run from here to there.</summary>
    private const int FirstAnimal = 16;

    private const int LastAnimal = 25;

    /// <summary>The animals, in the order of their classes.</summary>
    private static readonly AnimalKind[] Animals =
    [
        AnimalKind.Bird, AnimalKind.Cat, AnimalKind.Dog, AnimalKind.Horse, AnimalKind.Sheep, AnimalKind.Cow,
        AnimalKind.Elephant, AnimalKind.Bear, AnimalKind.Zebra, AnimalKind.Giraffe
    ];

    /// <summary>What a box of this class is drawn round, or nothing when we don't use the class.</summary>
    public static SpottedKind? KindOf(int number) => number switch
    {
        Person => SpottedKind.Person,
        >= FirstAnimal and <= LastAnimal => SpottedKind.Animal,
        _ => null
    };

    /// <summary>The animal's own name, or nothing when this class is no animal's.</summary>
    public static AnimalKind? AnimalOf(int number) =>
        KindOf(number) is SpottedKind.Animal ? Animals[number - FirstAnimal] : null;
}
