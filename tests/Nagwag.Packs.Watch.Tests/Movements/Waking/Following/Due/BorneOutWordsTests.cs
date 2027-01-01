using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Due;

/// <summary>All the checks of an AI's words after one another, on what a small model wrote of made-up scenes.</summary>
public sealed class BorneOutWordsTests
{
    /// <summary>What nobody needs to read goes, and news beside it stays whole.</summary>
    [TestCase("Man 1 in the orange jacket stands by the gate, which now seems open.",
        "Man 1 in the orange jacket stands by the gate.")]
    [TestCase("Woman 1 is in the middle of the frame, near the fence, and the gate is broken.",
        "Woman 1 is in the middle, near the fence.")]
    [TestCase("Woman 1 is gone from the view. Man 2 is still standing in the middle.",
        "Woman 1 is gone. Man 2 is still standing in the middle.")]
    [TestCase("I cannot see if the metal gate is open or closed.", "")]
    [TestCase("Man 1 is at your van, and the gate appears to be open. He is not holding anything visible.",
        "Man 1 is at your van.")]
    [TestCase("Get up and look now. Man 1 is climbing over the gate with a crowbar.",
        "Get up and look now. Man 1 is climbing over the gate with a crowbar.")]
    [TestCase("Woman 1 has left the frame, and she is carrying a box.", "Woman 1 has left, and she is carrying a box.")]
    public void WhatASmallModelWrote_IsCutToItsNews(string words, string told) =>
        Assert.That(new BorneOutWords().Keep(words, Look([])), Is.EqualTo(told));

    /// <summary>Who put something down has empty hands now, and that is news.</summary>
    [Test]
    public void EmptyHandsAfterSomethingWasPutDown_AreTold()
    {
        const string words = "She is not holding anything now.";
        var step = new RoomStep(DateTimeOffset.UnixEpoch, StepKind.PutDown, "P1", "put down a box");

        Assert.That(new BorneOutWords().Keep(words, Look([step])), Is.EqualTo(words));
    }

    /// <summary>What the person is warned of at once is told however late it comes, and all else isn't.</summary>
    [TestCase("Man 1 holds a crowbar.", true)]
    [TestCase("Man 1 is climbing over the gate.", true)]
    [TestCase("Man 1 is trying the gate.", true)]
    [TestCase("Man 1 stands by the van.", false)]
    public void OnlyAWarning_IsToldLate(string words, bool warns) =>
        Assert.That(BorneOutWords.Warns(words), Is.EqualTo(warns));

    private static RoomLook Look(RoomStep[] steps)
    {
        var gate = new StoryOther(OtherKind.Thing, "metal gate", ClothingColour.Black, OtherSize.Large, null, false,
            StorySpot.Left, null, "stands");
        return new RoomLook(DateTimeOffset.UnixEpoch, new StoryReading(1, false, [], [gate], "", "gate open"), [],
            steps, null);
    }
}
