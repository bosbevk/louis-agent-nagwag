using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Words;

/// <summary>What the program adds to an AI's words: a doubt they leave out, and never one they have already.</summary>
public sealed class DoubtsTests
{
    private static readonly SeenPerson Her = Wearing(1, PersonWord.Woman, ClothingKind.Shirt, ClothingColour.Blue);

    private static readonly SeenPerson Him = Wearing(2, PersonWord.Man, ClothingKind.Jacket, ClothingColour.Red);

    /// <summary>The words say of the only one in the photo that they look like somebody of before.</summary>
    [TestCase("The woman in the blue shirt looks like the one from before, seen again walking along the fence.")]
    [TestCase("The woman in the red jacket, who looks like the one seen before, is now crouching near the fence.")]
    [TestCase("Looks like woman 1 again, at the gate.")]
    [TestCase("Somebody who looks like the same person as before walks by.")]
    public void ADoubtTheWordsHave_IsNotSaidAgain(string said)
    {
        Assert.That(Doubts.Find([Her], said, inFull: null), Is.Null);
        Assert.That(Doubts.ListRead([Her], said, doubts: null), Is.EqualTo(new[] { Her }));
    }

    /// <summary>Words that leave out the doubt of one person get it added, never as if there were a second.</summary>
    [TestCase("The woman in the blue shirt walks along the fence.")]
    [TestCase("Somebody walks along the fence.")]
    [TestCase("She walks, and it looks like rain, as before.")]
    public void OfTheOnlyOne_TheDoubtIsAdded_ButNoSecondPerson(string said)
    {
        var doubts = Doubts.Find([Her], said, inFull: null)!;

        Assert.That((doubts.OnlyLooksLike.Single(), doubts.AlsoSees.Count), Is.EqualTo((Her, 0)));
    }

    /// <summary>Of two people, the one the words call by their clothes is read of, and the other is added.</summary>
    [Test]
    public void OfTwo_OnlyTheOneLeftOutIsAdded()
    {
        const string said = "The woman in the blue shirt, who looks like the one from before, is at the gate.";

        var doubts = Doubts.Find([Her, Him], said, inFull: null)!;

        Assert.That((doubts.OnlyLooksLike.Count, doubts.AlsoSees.Single()), Is.EqualTo((0, Him)));
    }

    private static SeenPerson Wearing(int number, PersonWord word, ClothingKind clothing, ClothingColour colour) =>
        new(number, word, new PersonLooks(clothing, colour, HatKind.None, ShoeKind.Shoes, CarriedThing.CannotTell),
            IsAgain: false, IsUnsure: true);
}
