using Nagwag.Bench.Cli.Telling.Names;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Bench.Cli.Tests.Telling.Names;

/// <summary>Nobody reads "woman 1". She is the one in the blue dress, and her clothes are told once.</summary>
public sealed class WornNamesTests
{
    private static readonly SeenPerson[] People =
    [
        Somebody(1, PersonWord.Woman, ClothingKind.Dress, ClothingColour.Blue),
        Somebody(2, PersonWord.Man, ClothingKind.Jacket, ClothingColour.Orange),
        Somebody(3, PersonWord.Man, ClothingKind.Jacket, ClothingColour.Orange),
        Somebody(4, PersonWord.Child, ClothingKind.CannotTell, ClothingColour.CannotTell),
        Somebody(5, PersonWord.Woman, ClothingKind.CannotTell, ClothingColour.Black)
    ];

    /// <summary>What a model or the program wrote, and what the person reads of it. Real Gemma wrote some.</summary>
    [TestCase("Woman 1 is at the gate.", "The woman in the blue dress is at the gate.")]
    [TestCase("Woman 1, a woman in a blue dress, is walking.", "The woman in the blue dress is walking.")]
    [TestCase("Woman 1 in a blue dress and man 2 in an orange jacket are there.",
        "The woman in the blue dress and the man in the orange jacket are there.")]
    [TestCase("Woman 1, in blue gloves, waits.", "The woman in the blue dress, in blue gloves, waits.")]
    [TestCase("Woman 1 waits. Woman 1 waves.", "The woman in the blue dress waits. The woman waves.")]
    [TestCase("Man 2 waits and man 3 waves.",
        "The man in the orange jacket waits and another man in the orange jacket waves.")]
    [TestCase("Man 2 waits. Looks like man 2 again.",
        "The man in the orange jacket waits. Looks like somebody from before.")]
    [TestCase("It looks like man 2 again.", "It looks like the man in the orange jacket again.")]
    [TestCase("I see woman 1's bag.", "I see the woman's bag.")]
    [TestCase("The child 4 runs to woman 5.", "The child runs to the woman in black.")]
    [TestCase("Man 9 has left.", "The man has left.")]
    [TestCase("I see a man 20 metres away, man 2.5 and 3 men.", "I see a man 20 metres away, man 2.5 and 3 men.")]
    public void NobodyIsCalledByTheirNumber(string written, string read) =>
        Assert.That(WornNames.Tell(written, People), Is.EqualTo(read));

    private static SeenPerson Somebody(int number, PersonWord word, ClothingKind clothing, ClothingColour colour) =>
        new(number, word, new PersonLooks(clothing, colour, HatKind.None, ShoeKind.Shoes, CarriedThing.CannotTell),
            IsAgain: false);
}
