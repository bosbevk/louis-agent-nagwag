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
        "Woman 1 is there: on the left, walking along the fence. Somebody is walking along the fence, on the left.";

    /// <summary>
    /// A sentence that only says it again, with the clothes or the things round it, or what couldn't be seen, isn't
    /// told. Real Gemma wrote most of them.
    /// </summary>
    [TestCase("Woman 1, a woman in a blue dress, is walking along the fence on the left. " +
              "The fence, an orange fence, is there.")]
    [TestCase("The van, a white van, is on the left.")]
    [TestCase("I cannot tell if this is the same person as before; what is in their hands is unknown.")]
    [TestCase("Her hands can't be seen.")]
    [TestCase("Woman 1's current position is unclear; I cannot tell if she is the same person.")]
    [TestCase("Woman 1 is still standing in the middle.")]
    [TestCase("Woman 1 continues to stand in the middle.")]
    [TestCase("I don't see what woman 1 is holding.")]
    [TestCase("A white van is parked on the left.")]
    [TestCase("Nothing new has changed in the scene.")]
    public void WhatSaysItAgain_IsLeftOut(string words) => Assert.That(Keep(words), Is.Empty);

    /// <summary>What adds something stays as it was written, and only whole sentences go.</summary>
    [TestCase("Woman 1 is walking along the fence. She holds a crowbar.", "She holds a crowbar.")]
    [TestCase("I can't tell what she wears; she is trying the gate.", "She is trying the gate.")]
    [TestCase("She holds something; I can't make out what.", "She holds something; I can't make out what.")]
    [TestCase("Get up and look now. Woman 1 is at your van, trying the door.",
        "Get up and look now. Woman 1 is at your van, trying the door.")]
    [TestCase("She is still standing there with a crowbar.", "She is still standing there with a crowbar.")]
    [TestCase("She continues to kick the gate.", "She continues to kick the gate.")]
    [TestCase("She runs; the gate is open.", "She runs; the gate is open.")]
    public void WhatAddsSomething_Stays(string words, string kept) => Assert.That(Keep(words), Is.EqualTo(kept));

    /// <summary>Who is where is news, unless the program told of them in that very place.</summary>
    [TestCase("She is at your van.")]
    [TestCase("Woman 1 is next to the van.")]
    [TestCase("Woman 1 is by the fence.")]
    [TestCase("The woman in the blue dress is on the right.")]
    [TestCase("Woman 1 is in the middle.")]
    [TestCase("She has the van.")]
    [TestCase("She is still at the van.")]
    [TestCase("The fence is behind the van.")]
    [TestCase("Another woman is there.")]
    [TestCase("A child is there.")]
    public void WhoIsWhere_Stays(string words) => Assert.That(Keep(words), Is.EqualTo(words));

    /// <summary>Who or what went is news, and so is what stands beside something that couldn't be told.</summary>
    [TestCase("The van isn't there.")]
    [TestCase("The woman is no longer there.")]
    [TestCase("Woman 1 is not visible now.")]
    [TestCase("P1 is not in view any more.")]
    [TestCase("I can't see the woman any more.")]
    [TestCase("She has left.")]
    [TestCase("I can't tell who it is, but she is at your van.")]
    [TestCase("It is not clear what she holds and she is at the van.")]
    public void WhoIsGone_Stays(string words) => Assert.That(Keep(words), Is.EqualTo(words));

    /// <summary>Once the program told that very thing, it is left out.</summary>
    [TestCase("Woman 1 is at the van. Somebody is at the van.", "Woman 1 is at your van.")]
    [TestCase("Woman 1 is no longer seen. I don't see them now.", "Woman 1 is gone.")]
    [TestCase("Woman 1 is no longer seen. I don't see them now.", "The woman is no longer there.")]
    [TestCase("The van is gone.", "The van isn't there any more.")]
    public void WhatTheProgramTold_IsLeftOut(string told, string words) => Assert.That(Keep(words, told), Is.Empty);

    /// <summary>Of two people only the one it was told of counts, and a thing gone is no person gone.</summary>
    [TestCase("Woman 1 is at the van. Man 2 is there: on the right. One is at the van, and one is on the right.",
        "Woman 1 is at the van, and man 2 is on the right.", "")]
    [TestCase("Woman 1 is at the van. Man 2 is there: on the right. One is at the van, and one is on the right.",
        "Man 2 is at the van.", "Man 2 is at the van.")]
    [TestCase("Woman 1 is at the van. Man 2 is there: on the right. One is at the van, and one is on the right.",
        "Man 2 is on the right and he is at the van.", "Man 2 is on the right and he is at the van.")]
    [TestCase("Woman 1 is no longer seen. The one in the blue dress is gone.", "Woman 1 is gone. Man 2 is gone.",
        "Man 2 is gone.")]
    [TestCase("The van is gone.", "The woman is gone.", "The woman is gone.")]
    [TestCase("Woman 1 is there: in the middle, standing, walking. Man 2 is there: on the right, standing. " +
              "Two people are there. One is walking in the middle, and one is standing on the right.",
        "Woman 1, a woman in a blue dress, is walking in the middle. Man 2 is standing on the right.", "")]
    public void OnlyTheSameOne_CountsAsTold(string told, string words, string kept) =>
        Assert.That(Keep(words, told, PersonWord.Woman, PersonWord.Man), Is.EqualTo(kept));

    /// <summary>A thing that came or stands elsewhere since the look before is news.</summary>
    [TestCase(StorySpot.Left, "")]
    [TestCase(StorySpot.Right, "A white van is parked on the left.")]
    [TestCase(null, "A white van is parked on the left.")]
    public void AThingThatCameOrMoved_Stays(StorySpot? before, string kept)
    {
        StoryOther[] others = before is { } spot ? [Thing("van", ClothingColour.White) with { Spot = spot }] : [];
        var earlier = new StoryReading(1, false, [], others, "", "");

        Assert.That(NewSentences.Keep("A white van is parked on the left.", Told, Look(PersonWord.Woman) with
        {
            Before = earlier
        }), Is.EqualTo(kept));
    }

    /// <summary>That nothing can be told or is held is never shown, whether the program told anything or not.</summary>
    [TestCase("I do not have enough information to describe what is happening now.")]
    [TestCase("There is not enough information to tell.")]
    [TestCase("There is insufficient detail to describe what she does.")]
    [TestCase("I am unable to describe what is happening.")]
    [TestCase("She is not holding anything visible.")]
    [TestCase("She isn't carrying anything.")]
    [TestCase("Her hands can't be seen.")]
    public void WhatTellsNothing_IsNeverShown(string words) => Assert.Multiple(() =>
    {
        Assert.That(NewSentences.TakeOutNothings(words, Look(PersonWord.Woman)), Is.Empty);
        Assert.That(Keep(words), Is.Empty);
    });

    /// <summary>Who came, is at something, holds something, left or put something down stays.</summary>
    [TestCase("She is at the gate, and is not holding anything visible.", "She is at the gate.")]
    [TestCase("A man is there, but I can't tell more.", "A man is there, but I can't tell more.")]
    [TestCase("I can't see the woman any more.", "I can't see the woman any more.")]
    [TestCase("I can't tell who it is, but she is at your van.", "I can't tell who it is, but she is at your van.")]
    [TestCase("She is no longer holding the bag.", "She is no longer holding the bag.")]
    [TestCase("She isn't holding anything any more.", "She isn't holding anything any more.")]
    [TestCase("She holds a crowbar.", "She holds a crowbar.")]
    [TestCase("It is too dark to see much.", "It is too dark to see much.")]
    public void WhatIsNews_Stays(string words, string kept) =>
        Assert.That(NewSentences.TakeOutNothings(words, Look(PersonWord.Woman)), Is.EqualTo(kept));

    /// <summary>
    /// That somebody holds what nobody can make out is told with that doubt. Any other doubt behind it goes, and so
    /// does this one where nothing is held.
    /// </summary>
    [TestCase("Man 1 stands at the gate. He holds something small; I can't make out what.", true)]
    [TestCase("She holds a small object. I can't tell what it is.", true)]
    [TestCase("She is carrying something, but I can't make out what.", true)]
    [TestCase("She holds something small; I can't make out what she does.", false)]
    [TestCase("She stands at the gate; I can't make out what.", false)]
    public void WhatSomebodyHoldsUnclearly_KeepsItsDoubt(string words, bool isKept)
    {
        var without = words.Replace(';', '.').Split(". I can't")[0];

        Assert.That(NewSentences.TakeOutNothings(words, Look(PersonWord.Woman)),
            Is.EqualTo(isKept ? words : $"{without}."));
    }

    private static string Keep(string words) => Keep(words, Told, PersonWord.Woman);

    private static string Keep(string words, string told) => Keep(words, told, PersonWord.Woman);

    private static string Keep(string words, string told, params PersonWord[] people) =>
        NewSentences.Keep(words, told, Look(people));

    private static RoomLook Look(params PersonWord[] people)
    {
        var looks = new PersonLooks(ClothingKind.Dress, ClothingColour.Blue, HatKind.None, ShoeKind.Shoes,
            CarriedThing.CannotTell);
        StoryPerson[] persons =
        [
            .. people.Select(word => new StoryPerson(new DescribedPerson(word, looks, null), StorySpot.Left, null,
                "walking along the fence", null))
        ];
        StoryOther[] others = [Thing("fence", ClothingColour.Orange), Thing("van", ClothingColour.White)];
        return new RoomLook(DateTimeOffset.UnixEpoch, new StoryReading(people.Length, false, persons, others, "", ""),
            [.. people.Select((word, at) => new SeenPerson(at + 1, word, looks, IsAgain: false))], [], null);
    }

    private static StoryOther Thing(string name, ClothingColour colour) =>
        new(OtherKind.Thing, name, colour, OtherSize.Large, null, false, StorySpot.Left, null, "");
}
