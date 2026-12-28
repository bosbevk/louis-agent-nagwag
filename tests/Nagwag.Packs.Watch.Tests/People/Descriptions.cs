using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Packs.Watch.Tests.People;

/// <summary>People as a reader may describe them, for every test that needs some.</summary>
internal static class Descriptions
{
    /// <summary>Looks of which every choice says something.</summary>
    public static PersonLooks Clear { get; } = new(ClothingKind.Coat, ClothingColour.Black, HatKind.Cap,
        ShoeKind.Boots, CarriedThing.Bag);

    /// <summary>Other looks as clear as those.</summary>
    public static PersonLooks Other { get; } = new(ClothingKind.Dress, ClothingColour.Red, HatKind.None,
        ShoeKind.Sandals, CarriedThing.Nothing);

    /// <summary>Looks of which no choice says anything.</summary>
    public static PersonLooks Unknown { get; } = new(ClothingKind.CannotTell, ClothingColour.CannotTell,
        HatKind.CannotTell, ShoeKind.CannotTell, CarriedThing.CannotTell);

    /// <summary>A man in the clear looks, who looks like this one on the list or like nobody.</summary>
    public static DescribedPerson Man(int? like = null) => new(PersonWord.Man, Clear, like);

    /// <summary>A picture with these people in it.</summary>
    public static LookReading Look(params DescribedPerson[] persons) =>
        new(new PictureReading([], [], persons.Length > 1 ? PeopleSeen.MoreThanOne : PeopleSeen.One, false), persons);
}
