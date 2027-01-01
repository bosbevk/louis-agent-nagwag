using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Words.Adding;

/// <summary>An animal is told of once in a visit for the same thing it does, by whoever tells of it.</summary>
public sealed class ToldAnimalsTests
{
    private const string Told = "A brown cat is lying on top of a ledge, in the middle.";

    /// <summary>The Manager says it in other words, right behind the program or at a later look.</summary>
    [TestCase("A brown cat is now visible lying on a ledge in the middle.")]
    [TestCase("The cat is still lying on the ledge.")]
    [TestCase("A cat is there.")]
    public void TheSameAgain_IsLeftOut(string words) => Assert.Multiple(() =>
    {
        Assert.That(NewSentences.Keep(words, Told, Look()), Is.Empty);
        Assert.That(NewSentences.TakeOutToldAnimals(words, Look(Told)), Is.Empty);
    });

    /// <summary>What it does now, another animal, and anything of a person stays.</summary>
    [TestCase("The cat is eating something.")]
    [TestCase("The cat is gone.")]
    [TestCase("A dog is lying on a ledge.")]
    [TestCase("A man is holding the cat.")]
    public void WhatIsNew_Stays(string words) =>
        Assert.That(NewSentences.TakeOutToldAnimals(words, Look(Told)), Is.EqualTo(words));

    /// <summary>One that was never told of is told, and so is one that went elsewhere.</summary>
    [TestCase(false, StorySpot.Middle)]
    [TestCase(true, StorySpot.Left)]
    public void AnUntoldOrMovedOne_Stays(bool wasTold, StorySpot before)
    {
        const string words = "A brown cat is lying on a ledge in the middle.";
        var look = (wasTold ? Look(Told) : Look()) with { Before = Reading(before) };

        Assert.That(NewSentences.TakeOutToldAnimals(words, look), Is.EqualTo(words));
    }

    private static RoomLook Look(params string[] told) =>
        new(DateTimeOffset.UnixEpoch, Reading(StorySpot.Middle), [], [], null) { Told = told };

    private static StoryReading Reading(StorySpot spot) => new(0, false, [],
    [
        new StoryOther(OtherKind.Cat, "cat", ClothingColour.Brown, OtherSize.Small, null, false, spot, null,
            "lying on ledge")
    ], "", "");
}
