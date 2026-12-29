using LouisAgent.Choices;
using Nagwag.Packs.Watch.People;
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

    /// <summary>
    /// What the chat makes of a picture with these people: each their word, five looks, and the number the reader
    /// says, "else" for somebody else or "?" when it can't tell.
    /// </summary>
    public static IReadOnlyList<SeenPerson> Show(PeopleInThisChat people, params string[] readings) =>
        people.Name(Look([.. readings.Select(Read)]), people.List());

    /// <summary>
    /// Somebody's name for a test, with a question mark behind it when there is a doubt or no number yet. Nobody else
    /// ever reads it so.
    /// </summary>
    public static string TellDoubt(SeenPerson person) => person switch
    {
        { Number: null } => $"{person.TellName()} ?",
        { OnlyLooksAlike: true } => $"{person.TellName()}?",
        _ => person.TellName()
    };

    private static DescribedPerson Read(string reading)
    {
        var words = reading.Split(' ');
        var looks = new PersonLooks(Of<ClothingKind>(words[1]), Of<ClothingColour>(words[2]), Of<HatKind>(words[3]),
            Of<ShoeKind>(words[4]), Of<CarriedThing>(words[5]));
        int? like = int.TryParse(words[6], out var number) ? number : null;
        return new DescribedPerson(Of<PersonWord>(words[0]), looks, like) { IsSomebodyElse = words[6] == "else" };

        static T Of<T>(string word)
            where T : struct, Enum => Enum.GetValues<T>().Single(choice => choice.Wire() == word);
    }
}
