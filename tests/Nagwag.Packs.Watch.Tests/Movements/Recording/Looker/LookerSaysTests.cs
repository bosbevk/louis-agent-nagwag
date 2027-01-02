using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Recording.Looker;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Tests.Movements.Recording.Looker;

/// <summary>What is kept of the Looking agent's word. Only a whole answer can say nobody was there.</summary>
public sealed class LookerSaysTests
{
    private static readonly SecondOpinion ADogCloseUp = new([CloseUpSeen.Animal], null, "");

    /// <summary>An answer that contradicts itself is a maybe; one that may have missed somebody can't tell.</summary>
    [TestCase(0, null, false, ModelSaid.Nobody)]
    [TestCase(1, null, false, ModelSaid.Person)]
    [TestCase(0, SomebodySeen.Yes, false, ModelSaid.Mismatch)]
    [TestCase(0, null, true, ModelSaid.CannotTell)]
    [TestCase(null, null, false, ModelSaid.CannotTell)]
    public void AWholeAnswer_SaysWhoIsThere(int? count, SomebodySeen? somebody, bool mayBeMore, ModelSaid said)
    {
        var story = Story(count) with { MayBeMore = mayBeMore, Opinion = new SecondOpinion([], somebody, "") };

        Assert.That(LookerSays.Of(Read(story)), Is.EqualTo(new LookerSays(said)));
    }

    /// <summary>A vehicle that only stands there is no moving one, and an animal is told apart from both.</summary>
    [TestCase(OtherKind.Vehicle, "parked", false, false)]
    [TestCase(OtherKind.Vehicle, "standing by the gate", false, false)]
    [TestCase(OtherKind.Vehicle, "", false, false)]
    [TestCase(OtherKind.Vehicle, "driving along the road", false, true)]
    [TestCase(OtherKind.Thing, "moving", false, false)]
    [TestCase(OtherKind.Dog, "lying down", true, false)]
    public void WhatElseIsThere_IsToldApart(OtherKind kind, string does, bool isAnimal, bool isMoving)
    {
        var other = new StoryOther(kind, "", ClothingColour.White, OtherSize.Large, null, false, StorySpot.Right, null,
            does);

        Assert.That(LookerSays.Of(Read(Story(0, other))),
            Is.EqualTo(new LookerSays(ModelSaid.Nobody, isAnimal, isMoving)));
    }

    /// <summary>A few photos read together tell of an animal by a step it took or by a close-up of it.</summary>
    [Test]
    public void AnAnimalOverAFewPhotos_IsSeen([Values] bool isInACloseUp)
    {
        var step = new DoingStep(DoingWho.Animal, default, 1, 2, "");
        var answer = isInACloseUp ? Answer([]) with { Opinion = ADogCloseUp } : Answer([step]);

        Assert.That(LookerSays.Of(Read(answer, null)), Is.EqualTo(new LookerSays(ModelSaid.Nobody, SawAnimal: true)));
    }

    /// <summary>A reading that failed says nothing, nor does a quick look that saw nobody.</summary>
    [Test]
    public void NoWholeAnswer_SaysNothing()
    {
        Assert.That(LookerSays.Of(Read(null, ReadingFailure.TimedOut)), Is.Null);
        Assert.That(LookerSays.Of(Quick(0)), Is.Null);
        Assert.That(LookerSays.Of(Quick(1)), Is.EqualTo(new LookerSays(ModelSaid.Person)));
    }

    private static StoryReading Story(int? count, params StoryOther[] others) => new(count, false, [], others, "", "");

    private static DoingReading Answer(IReadOnlyList<DoingStep> steps) => new(steps, "", DoingSeen.Clear) { Count = 0 };

    private static WatchPhotoRead Read(StoryReading story) =>
        new(Photo(), WatchPhotoStage.Story, null, null) { Story = story };

    private static WatchPhotoRead Read(DoingReading? answer, ReadingFailure? failure) =>
        new(Photo(), WatchPhotoStage.Action, null, null)
        {
            Action = new WatchActionRead(null, [], failure) { Answer = answer }
        };

    private static WatchPhotoRead Quick(int count) => new(Photo(), WatchPhotoStage.First, null, null, count);

    private static EyePhoto Photo() => new(new byte[] { 1 }, "");
}
