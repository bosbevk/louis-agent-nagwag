using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Scenes.Yard;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Scenes;

/// <summary>How somebody moved, worked out from places and times alone.</summary>
public sealed class MovementWordsTests
{
    /// <summary>
    /// In from the left, away from the camera, a while out of sight, then back nearer and out of view.
    /// </summary>
    [Test]
    public void AWalkUpAndBack_IsToldLegByLeg()
    {
        var told = Tell(Point(-1, null), Feet(0, 4, 70, 24), Feet(8, 14, 66, 18), Feet(15, 21, 62, 14), Point(22, null),
            Feet(29, 23, 62, 14), Feet(34, 14, 66, 18), Feet(40, 4, 70, 24), Point(47, null));

        Assert.That(told, Is.EqualTo(new[]
        {
            "18:20:00 P1 came in from the left, first at 4%.",
            "18:20:00 to 18:20:15 P1 went to the right, went further away, from 4% to 21% from the left.",
            "18:20:15 to 18:20:29 P1 wasn't seen, then was seen again, from 21% to 23% from the left.",
            "18:20:29 to 18:20:40 P1 turned around and went to the left, came nearer, from 23% to 4% from the left.",
            "18:20:40 P1 last seen, 4% from the left. Not seen after that."
        }));
    }

    /// <summary>Who bends or sits down gets a lower box with their feet where they were, and goes nowhere.</summary>
    [Test]
    public void WhoBendsDown_DoesNotGoAway() => Assert.That(
        Tell(Feet(0, 50, 70, 24), Feet(1, 50, 70, 14), Feet(2, 50, 70, 24)), Has.Count.EqualTo(1));

    /// <summary>
    /// "Came in" needs a photo without them before it, and a way that begins with that walk. Otherwise they may have
    /// stood at the edge all along.
    /// </summary>
    [Test]
    public void AtTheEdgeFromTheStart_IsOnlyFirstSeen()
    {
        var fromTheStart = Tell(Point(0, 4), Point(2, 20));
        var stoodThere = Tell(Point(-1, null), Point(0, 4), Point(4, 4), Point(8, 4), Point(10, 20));

        Assert.That((fromTheStart[0], stoodThere[0]),
            Is.EqualTo(("18:20:00 P1 first seen, 4% from the left.", "18:20:00 P1 first seen, 4% from the left.")));
    }

    /// <summary>Two photos far apart in time don't show what was between them, so they are no standing still.</summary>
    [Test]
    public void TwoPhotos_AreNoStandingStill() =>
        Assert.That(Tell(Point(0, 50), Point(10, 50)), Has.Count.EqualTo(1));

    /// <summary>A box that shivers round somebody who stands still is no walk, however long it goes on.</summary>
    [Test]
    public void AShiveringBox_StandsStill()
    {
        var told = Tell([.. Enumerable.Range(0, 60).Select(photo =>
            Point(photo * 0.5, 50 + photo % 3 - 1, 24 + photo % 2 * 2))]);

        Assert.That(told, Is.EqualTo(new[]
        {
            "18:20:00 P1 first seen, 49% from the left.",
            "18:20:00 to 18:20:29 P1 stood still or stayed in one place, from 49% to 49% from the left."
        }));
    }

    /// <summary>A slow walk is one, though no two photos half a second apart show it.</summary>
    [Test]
    public void ASlowWalk_IsAWalk()
    {
        var told = Tell([.. Enumerable.Range(0, 41).Select(photo => Point(photo * 0.5, 30 + photo))]);

        Assert.That(told[^1], Is.EqualTo(
            "18:20:00 to 18:20:20 P1 went to the right, from 30% to 70% from the left."));
    }

    /// <summary>
    /// Two cross, and the number of one jumps over to the other: no walk is made of the jump, and it may be somebody
    /// else from there on.
    /// </summary>
    [Test]
    public void WhenTwoCross_ANumberThatJumps_MayBeTheOther()
    {
        var told = Tell(Point(0, 20), Point(1, 27), Point(2, 34), Point(2.5, 76), Point(3, 69), Point(4, 62));

        Assert.That(told, Is.EqualTo(new[]
        {
            "18:20:00 P1 first seen, 20% from the left.",
            "18:20:00 to 18:20:02 P1 went to the right, from 20% to 34% from the left.",
            "18:20:02 to 18:20:02 P1 was lost, then seen again, maybe somebody else, from 34% to 76% from the left.",
            "18:20:02 to 18:20:04 P1 went to the left, from 76% to 62% from the left."
        }));
    }

    /// <summary>Too far apart in place or time, it may be somebody else, and no walk is made of it.</summary>
    [TestCase(1, 90)]
    [TestCase(60, 32)]
    public void TooFarApart_MayBeSomebodyElse(double later, double middle)
    {
        var told = Tell(Point(0, 30), Point(later, middle));

        Assert.That(told, Has.Count.EqualTo(2).And.None.Contains("went"));
        Assert.That(told[1], Does.Contain("maybe somebody else"));
    }

    /// <summary>Somebody cut off by the lower edge gets a shorter box, which is no going away.</summary>
    [Test]
    public void WhoIsCutByTheEdge_DoesNotGoAway()
    {
        var cut = new SeenPoint(At(2), new(0.46, 0.7, 0.08, 0.3));

        Assert.That(Tell(new SeenPoint(At(0), new(0.46, 0.4, 0.08, 0.55)), cut), Has.Count.EqualTo(1));
    }

    /// <summary>Whose feet are this far down, so how near they are goes with how high they are.</summary>
    private static SeenPoint Feet(double second, double middle, double feet, double high) =>
        new(At(second), Box(middle, feet, high));

    private static IReadOnlyList<string> Tell(params SeenPoint[] points) =>
        [.. new MovementWords("P1", TellTime).Tell(points).Select(line => line.Words)];
}
