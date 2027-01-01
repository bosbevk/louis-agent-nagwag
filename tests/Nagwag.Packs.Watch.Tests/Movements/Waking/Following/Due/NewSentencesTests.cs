using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Due;

/// <summary>Once the program told what happened, the AI's words are there for what they add alone.</summary>
public sealed class NewSentencesTests
{
    private const string Told =
        "P1 is there: on the left, walking along B1. Somebody is walking along the fence, on the left.";

    /// <summary>
    /// A sentence that only says it again, with the clothes or the things round it, or what couldn't be seen, isn't
    /// told. Real Gemma wrote most of them.
    /// </summary>
    [TestCase("Woman 1, a woman in a blue dress, is walking along the fence on the left. " +
              "The fence, an orange fence, is there.")]
    [TestCase("The van, a white van, is on the left.")]
    [TestCase("Woman 1 is not visible now.")]
    [TestCase("Woman 1 may be a different person now; I cannot tell what is in their hands.")]
    [TestCase("Woman 1 is still standing in the middle.")]
    [TestCase("Woman 1 continues to stand in the middle.")]
    [TestCase("I don't see what woman 1 is holding.")]
    [TestCase("A white van is parked on the left.")]
    [TestCase("Nothing new has changed in the scene.")]
    public void WhatSaysItAgain_IsLeftOut(string words) => Assert.That(Keep(words), Is.Empty);

    /// <summary>What adds something stays as it was written, and only whole sentences go.</summary>
    [TestCase("Woman 1 is walking along the fence. She holds a crowbar.", "She holds a crowbar.")]
    [TestCase("I can't tell what she wears; she is trying the gate.", "She is trying the gate.")]
    [TestCase("She holds something; I can't make out what.", "She holds something.")]
    [TestCase("Get up and look now. Woman 1 is at your van, trying the door.",
        "Get up and look now. Woman 1 is at your van, trying the door.")]
    [TestCase("She is still standing there with a crowbar.", "She is still standing there with a crowbar.")]
    [TestCase("She continues to kick the gate.", "She continues to kick the gate.")]
    [TestCase("She runs; the gate is open.", "She runs; the gate is open.")]
    public void WhatAddsSomething_Stays(string words, string kept) => Assert.That(Keep(words), Is.EqualTo(kept));

    private static string Keep(string words)
    {
        var looks = new PersonLooks(ClothingKind.Dress, ClothingColour.Blue, HatKind.None, ShoeKind.Shoes,
            CarriedThing.CannotTell);
        var person = new StoryPerson(new DescribedPerson(PersonWord.Woman, looks, null), StorySpot.Left, null,
            "walking along the fence", null);
        StoryOther[] others = [Thing("fence", ClothingColour.Orange), Thing("van", ClothingColour.White)];
        var look = new RoomLook(DateTimeOffset.UnixEpoch, new StoryReading(1, false, [person], others, "", ""),
            [new SeenPerson(1, PersonWord.Woman, looks, IsAgain: false)], [], null);
        return NewSentences.Keep(words, Told, look);
    }

    private static StoryOther Thing(string name, ClothingColour colour) =>
        new(OtherKind.Thing, name, colour, OtherSize.Large, null, false, StorySpot.Left, null, "");
}
