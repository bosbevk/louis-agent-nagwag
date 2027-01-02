using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Members.Fixed;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Placing;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Scenes;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Due;

/// <summary>A gate is only said to be open when somebody was at it, or it was read as shut before.</summary>
public sealed class StandingWordsTests
{
    /// <summary>
    /// The form has "gate open" as what changed, and nothing bears it out, so that part goes and the rest stays.
    /// </summary>
    [TestCase("The woman is walking past the metal gate, which is now open.",
        "The woman is walking past the metal gate.")]
    [TestCase("She is near the fence, and the gate appears to be open.", "She is near the fence.")]
    [TestCase("The gate appears to be open.", "")]
    [TestCase("The gate is open and the woman is at your van.", "The woman is at your van.")]
    [TestCase("She runs; the gate is open.", "She runs.")]
    [TestCase("She walks by with the gate open.", "She walks by.")]
    [TestCase("She stands at the open gate.", "She stands at the gate.")]
    [TestCase("She passes an open orange gate.", "She passes an orange gate.")]
    [TestCase("She is at the fence. It is broken.", "She is at the fence.")]
    [TestCase("The gate is open behind her.", "")]
    public void WhatNothingBearsOut_Goes(string words, string told) =>
        Assert.That(TakeOut(words, "walks past gate"), Is.EqualTo(told));

    /// <summary>A gate that somebody is seen to open is news, in every wording.</summary>
    [TestCase("opens the gate")]
    [TestCase("open gate")]
    [TestCase("is pushing the metal gate")]
    public void AGateSomebodyOpens_IsTold(string does) => Assert.Multiple(() =>
    {
        const string words = "The gate is now open. The man walks in, with the gate open.";
        Assert.That(TakeOut(words, does), Is.EqualTo(words));
    });

    /// <summary>The photos between two looks may be the only ones that show it.</summary>
    [Test]
    public void AGateOpenedBetweenTheLooks_IsTold()
    {
        var action = new DoingReading([new DoingStep(DoingWho.Only, DoingKind.Opens, 1, 2, "gate")], "walks",
            DoingSeen.Clear);

        Assert.That(StandingWords.TakeOut("The gate is open.", new StandingProof(Look("walks", []), null, action)),
            Is.EqualTo("The gate is open."));
    }

    /// <summary>
    /// A gate the Looking agent has open in every photo was open all along. It is told once it was read as shut before,
    /// and not again after that.
    /// </summary>
    [TestCase(null, null, "")]
    [TestCase(Standing.Open, 0, "The gate is open.")]
    [TestCase(Standing.Open, -3, "")]
    [TestCase(Standing.Closed, 0, "")]
    public void AnOpenGate_IsToldWhenItTurned(Standing? turned, int? seconds, string told)
    {
        var look = Look("walks past gate", [Thing("metal gate", "stands open")]);
        if (turned is { } way && seconds is { } ago)
            look = look with { Turned = [new StandingTurn(look.At.AddSeconds(ago), "gate is open", way)] };

        Assert.That(StandingWords.TakeOut("The gate is open.", new StandingProof(look, null, null)),
            Is.EqualTo(told));
    }

    /// <summary>
    /// That the gate is broken counts by the Looking agent's own word, until it said something else of it in the same
    /// visit.
    /// </summary>
    [TestCase("is broken", "", "The gate is broken.")]
    [TestCase("is broken", "is closed", "")]
    [TestCase("stands", "", "")]
    public void TheGatesOwnEntry_CountsWhileItHoldsStill(string now, string before, string told)
    {
        var gate = new SceneThing(new SceneId(SceneIdKind.Thing, 1), SceneCertainty.Sure, Yard.Seen(0, 40),
            ScenePlace.GuessOf(StorySpot.Left))
        { Name = "wooden gate" };
        SceneHappening[] happened =
            before.Length == 0 ? [] : [new SceneHappening(Yard.At(1), gate.Id, before, SceneSource.LookingAgent)];
        var scene = new Scene(Yard.At(40), Yard.Background)
        {
            Things = [gate],
            Happened = happened
        };
        var look = Look("walks past gate", [Thing("metal gate", now)]);

        Assert.That(StandingWords.TakeOut("The gate is broken.", new StandingProof(look, scene, null)),
            Is.EqualTo(told));
    }

    /// <summary>What is no such thing, or says where somebody is, is left as it was written.</summary>
    [TestCase("The van's door is open.")]
    [TestCase("She is at the gate.")]
    [TestCase("The man is moved by it.")]
    [TestCase("The bag is open.")]
    [TestCase("She opened the gate.")]
    [TestCase("The woman is standing at the gate and the man is at the van.")]
    public void AllElse_Stays(string words) => Assert.That(TakeOut(words, "walks"), Is.EqualTo(words));

    private static string TakeOut(string words, string does) =>
        StandingWords.TakeOut(words, new StandingProof(Look(does, [Thing("metal gate", "stands")]), null, null));

    private static RoomLook Look(string does, StoryOther[] others)
    {
        var looks = new PersonLooks(ClothingKind.Dress, ClothingColour.Blue, HatKind.None, ShoeKind.Shoes,
            CarriedThing.CannotTell);
        var person = new StoryPerson(new DescribedPerson(PersonWord.Woman, looks, null), StorySpot.Left, null, does,
            null);
        return new RoomLook(DateTimeOffset.UnixEpoch, new StoryReading(1, false, [person], others, "", "gate open"),
            [], [], null);
    }

    private static StoryOther Thing(string name, string does) =>
        new(OtherKind.Thing, name, ClothingColour.Black, OtherSize.Large, null, false, StorySpot.Left, null, does);
}
