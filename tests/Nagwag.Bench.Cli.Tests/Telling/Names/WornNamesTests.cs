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

    /// <summary>Whoever a model named twice is named once, in whatever order it did. Real Gemma wrote most.</summary>
    [TestCase("Woman 1 is a woman in a blue dress walking past the gate.",
        "The woman in the blue dress is walking past the gate.")]
    [TestCase("Woman 1 is a woman in a blue dress who is walking along the orange fence.",
        "The woman in the blue dress is walking along the orange fence.")]
    [TestCase("Woman 1 is a woman in a blue dress who holds a crowbar.",
        "The woman in the blue dress holds a crowbar.")]
    [TestCase("Woman 1 is a woman in a blue dress.", "The woman in the blue dress is there.")]
    [TestCase("Woman 5 is a woman in black near the van.", "The woman in black is near the van.")]
    [TestCase("A woman in a blue dress, woman 1, is near the gate.", "The woman in the blue dress is near the gate.")]
    [TestCase("An adult man in an orange jacket, man 2, is at the van.", "The man in the orange jacket is at the van.")]
    [TestCase("I see a man in an orange jacket (man 2).", "I see the man in the orange jacket.")]
    [TestCase("Man 2, who looks like a man in an orange jacket and cap, is on the left.",
        "The man in the orange jacket, in a cap, is on the left.")]
    [TestCase("The person man 2 waits.", "The man in the orange jacket waits.")]
    [TestCase("There is a new person, person 6, on the right.", "There is a new person on the right.")]
    [TestCase("Person 6, a new person in an orange jacket, is near the gate.",
        "A new person in an orange jacket is near the gate.")]
    [TestCase("I see person 6, a person in a cap.", "I see a person in a cap.")]
    [TestCase("Child 4 is a child in a red coat running.", "A child in a red coat is running.")]
    [TestCase("Man 2 is next to a white van, the van, on the left.",
        "The man in the orange jacket is next to a white van on the left.")]
    [TestCase("She is by the orange fence the fence, near the dog, a brown dog.",
        "She is by the orange fence near a brown dog.")]
    public void WhoeverIsNamedTwice_IsNamedOnce(string written, string read) =>
        Assert.That(WornNames.Tell(written, People), Is.EqualTo(read));

    /// <summary>Somebody else beside them stays, and so do clothes that differ, which may be news.</summary>
    [TestCase("Woman 1 is a woman in a red coat now.", "The woman in the blue dress is a woman in a red coat now.")]
    [TestCase("A man in a red jacket, man 2, is at the van.", "A man in a red jacket is at the van.")]
    [TestCase("Woman 1, a woman in a blue dress and man 2 wait.",
        "The woman in the blue dress and the man in the orange jacket wait.")]
    [TestCase("She passes the van, the gate and a white car.", "She passes the van, the gate and a white car.")]
    [TestCase("I see person 6, a dog and a cat.", "I see person 6, a dog and a cat.")]
    [TestCase("The person near man 2 waits.", "The person near the man in the orange jacket waits.")]
    public void WhatSaysMore_Stays(string written, string read) =>
        Assert.That(WornNames.Tell(written, People), Is.EqualTo(read));

    private static SeenPerson Somebody(int number, PersonWord word, ClothingKind clothing, ClothingColour colour) =>
        new(number, word, new PersonLooks(clothing, colour, HatKind.None, ShoeKind.Shoes, CarriedThing.CannotTell),
            IsAgain: false);
}
