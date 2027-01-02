using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Before;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Tests.Movements.Story.Room;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Due.Plainer.Sides;

/// <summary>
/// Where somebody is comes from the person finder's box and never from the AI's word. The boxes and the AI's line are
/// those of a kept event, in which one in an orange jacket stood at a gate.
/// </summary>
public sealed class SideFromTheBoxTests
{
    private const string Line = "An adult in an orange jacket is standing near a gate in the middle.";

    private static readonly ViewArea AtTheRight = new(0.9, 0.37, 0.08, 0.6);
    private static readonly ViewArea InTheMiddle = new(0.47, 0.39, 0.07, 0.52);

    /// <summary>In the box of before nobody is on another side, whatever the AI says.</summary>
    [TestCase(Line)]
    [TestCase("Person 1 is now in the middle.")]
    [TestCase("They are on the left now.")]
    [TestCase("Somebody is standing in the middle of the area.")]
    public void TheSameBox_IsNoNewSide(string words) =>
        Assert.That(Keep(After(InABox(AtTheRight)), words), Is.Empty);

    /// <summary>With no answer of the finder for the photo, the side the reader gives is no news either.</summary>
    [TestCase(Line)]
    [TestCase("Person 1 is now in the middle.")]
    public void WithoutABox_ASideAloneIsNoNews(string words)
    {
        var visit = After(InOrange(StorySpot.Middle));

        Assert.That(visit.Last.Untold.Select(step => step.Kind), Has.None.EqualTo(StepKind.Moved));
        Assert.That(Keep(visit, words), Is.Empty);
    }

    /// <summary>The next box is held against the last one, and not against the guess between them.</summary>
    [Test]
    public void AGuessBetweenTwoBoxes_MovesNobody()
    {
        var visit = After(InOrange(StorySpot.Middle));
        visit.See(InABox(AtTheRight));

        Assert.That(visit.Last.Untold.Select(step => step.Kind), Has.None.EqualTo(StepKind.Moved));
    }

    /// <summary>In the kept event the second box was in the middle, so there the line was right.</summary>
    [Test]
    public void AnotherBox_IsNews()
    {
        var visit = After(InABox(InTheMiddle));

        Assert.That(visit.Last.Untold.Select(step => step.Kind), Has.Some.EqualTo(StepKind.Moved));
        Assert.That(Keep(visit, Line), Is.EqualTo(Line));
        Assert.That(Keep(visit, "Person 1 is now in the middle."), Is.Not.Empty);
        Assert.That(Keep(visit, "Person 1 is on the left."), Is.Empty, "the box is elsewhere");
    }

    /// <summary>What they do and a warning come all the same, also with a side that is no news.</summary>
    [TestCase("Person 1 opens the gate in the middle.")]
    [TestCase("Person 1 is climbing over the gate in the middle.")]
    [TestCase("Get up and look now. Person 1 has a crowbar.")]
    public void ANewDeed_StillComes(string words)
    {
        var visit = After(InABox(AtTheRight, "opens the gate, climbs over the gate, has a crowbar"));

        Assert.That(Keep(visit, words), Is.EqualTo(words));
    }

    /// <summary>The visit after this second look, once the program told of the first.</summary>
    private static PlayedVisit After(StoryPerson second)
    {
        var visit = new PlayedVisit { HasAFinder = true };
        visit.See(InABox(AtTheRight), AGate());
        visit.See(second, AGate());
        return visit;
    }

    private static StoryPerson InABox(ViewArea box, string does = "standing near a gate") =>
        InOrange(box == AtTheRight ? StorySpot.Right : StorySpot.Middle, does) with { Area = box, IsInABox = true };

    private static StoryPerson InOrange(StorySpot spot, string does = "standing near a gate") =>
        Who("person jacket orange none boots 1", "standing", does, holds: null) with { Spot = spot };

    private static StoryOther AGate() => What("thing brown medium", "gate");

    /// <summary>What is left of the AI's words about the last look, after the program's line about the first.</summary>
    private static string Keep(PlayedVisit visit, string words)
    {
        var last = new LastTold();
        last.Note("Person 1 in an orange jacket is standing near a gate, on the right.", visit.Last);
        return last.TakeOut(words, visit.Last);
    }
}
