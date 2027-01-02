using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Ways;

/// <summary>Which way somebody went is told by the boxes alone, once for each walk, and never as a guess.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class VisitWaysTests
{
    private const string Man = "man hoodie black none boots ?";
    private const string Woman = "woman dress red none shoes ?";
    private const string Right = "They went to the right.";
    private const double There = 0.45;

    private readonly PlayedVisit _visit = new();

    /// <summary>A walk is told in the one's own words, either way.</summary>
    [TestCase(0.05, "They went to the right.")]
    [TestCase(-0.05, "They went to the left.")]
    public void AWalk_IsTold(double step, string told)
    {
        _visit.Tell(At(Man, There));

        Assert.That(Ways(Way(There, step)), Is.EqualTo(told));
    }

    /// <summary>Nearer and further are told too, by themselves and behind the way across.</summary>
    [TestCase(0, 1.2, "They came nearer.")]
    [TestCase(0, 0.8, "They went further away.")]
    [TestCase(0.05, 1.2, "They went to the right and came nearer.")]
    [TestCase(0.05, 0.8, "They went to the right and went further away.")]
    [TestCase(-0.05, 1.2, "They went to the left and came nearer.")]
    [TestCase(-0.05, 0.8, "They went to the left and went further away.")]
    public void NearerAndFurther_AreTold(double step, double growth, string told)
    {
        _visit.Tell(At(Man, There));

        Assert.That(Ways(WayOf([.. Enumerable.Range(0, 4).Select(at => Grown(at, step, Math.Pow(growth, at)))])),
            Is.EqualTo(told));
    }

    /// <summary>Whoever sways, or whom the boxes can't follow, isn't told of, and neither as standing still.</summary>
    [Test]
    public void WhoeverSways_IsNotToldOf()
    {
        _visit.Tell(At(Man, There));

        Assert.That(Ways(Way(There, 0.002)), Is.Empty);
        Assert.That(Ways(Way(There, 0.05) with { Legs = [] }), Is.Empty);
    }

    /// <summary>One walk over several packets is told once, and turning back is news.</summary>
    [Test]
    public void OneWalk_IsToldOnce()
    {
        _visit.Tell(At(Man, There));

        string[] told = [Ways(Way(There, 0.05, 4)), Ways(Way(There, 0.05, 8)), Ways(Way(There, 0.05, 6, back: 4))];

        Assert.That(told, Is.EqualTo(new[] { "They went to the right.", "", "They went to the left." }));
    }

    /// <summary>
    /// That they come nearer too is left out once the side was told, so one walk is one sentence. The scene has it.
    /// </summary>
    [TestCase(1.2, "came nearer")]
    [TestCase(0.8, "went further away")]
    public void WhatShowsLaterOfOneWalk_IsNotToldApart(double growth, string later)
    {
        _visit.Tell(At(Man, There));
        string[] told = [Ways(WayOf(Walk(4))), Ways(WayOf(Walk(8)))];
        _visit.Tell();
        _visit.Tell();

        Assert.That(told, Is.EqualTo(new[] { "They went to the left.", "" }));
        Assert.That(_visit.Scene, Does.Contain($"gone, went to the left and {later}"));

        ViewArea[] Walk(int photos) =>
            [.. Enumerable.Range(0, photos).Select(at => Grown(at, -0.05, Math.Pow(growth, Math.Max(0, at - 3))))];
    }

    /// <summary>A walk that ended too long ago is told to nobody.</summary>
    [Test]
    public void AnOldWalk_IsNotTold()
    {
        _visit.Tell(At(Man, There));

        Assert.That(_visit.TellWays(_visit.Now.AddSeconds(60), Way(There, 0.05)), Is.Empty);
    }

    /// <summary>A walk that was over before the first look at somebody is told once they are known.</summary>
    [Test]
    public void AWalkOfBefore_IsToldOnceTheyAreKnown()
    {
        _visit.Tell();
        var way = Way(There, 0.05);
        var early = Ways(way);
        _visit.Tell(At(Man, There + 0.15));

        Assert.That((early, Ways(way), Ways(way)), Is.EqualTo(("", Right, "")));
    }

    /// <summary>Whoever walks out of the picture is gone that way, and whoever stood there last just is gone.</summary>
    [TestCase(0, "They are gone.")]
    [TestCase(6, "They are gone. I didn't see which way they went.")]
    public void WhoeverWalksOut_IsGoneThatWay(int stands, string gone)
    {
        _visit.Tell(At(Man, There));
        var way = Ways(WayOf([.. Enumerable.Range(0, 4 + stands).Select(at => Box(There + (0.05 * Math.Min(at, 3))))]));

        Assert.That((way, $"{_visit.Tell()}{_visit.Tell()}{_visit.Tell()}"), Is.EqualTo((Right, gone)));
    }

    /// <summary>Every form of the scene, and the story for the chat, say which way whoever walked out went.</summary>
    [TestCase(-0.05, 0, "gone, went to the left")]
    [TestCase(0.05, 0, "gone, went to the right")]
    [TestCase(0.05, 6, "gone, nobody saw which way")]
    public void WhoeverIsGone_HasTheirWayInTheScene(double step, int stands, string how)
    {
        _visit.Tell(At(Man, There));
        Ways(WayOf([.. Enumerable.Range(0, 4 + stands).Select(at => Box(There + (step * Math.Min(at, 3))))]));
        _visit.Tell();
        _visit.Tell();
        var json = new SceneSetup([SceneForm.Json]).Write(_visit.TakeScene().Scene, at => $"{at:HH:mm:ss}");

        Assert.Multiple(() =>
        {
            Assert.That(_visit.Scene, Does.Contain($"{how}, the rest is as last seen").And.Contain($"P1 is {how}"));
            Assert.That(json, Does.Contain($"{how}, the rest is as last seen").And.Contain($"is {how}"));
            Assert.That(_visit.Scene.Contains("nobody saw"), Is.EqualTo(stands > 0));
            Assert.That(_visit.Story, Does.Contain(stands > 0 ? "gone, wasn't seen leaving" : how));
        });
    }

    /// <summary>Whoever is back isn't gone any way.</summary>
    [Test]
    public void WhoeverIsBack_IsNotGoneThatWay()
    {
        _visit.Tell(At(Man, There));
        Ways(Way(There, -0.05));
        _visit.Tell();
        _visit.Tell();
        _visit.Tell(At("man hoodie black none boots 1", There));

        Assert.That(_visit.Scene, Does.Contain("here since").And.Not.Contain("gone, went"));
    }

    /// <summary>A packet that is read late shows the walk before the last one, which isn't told again.</summary>
    [Test]
    public void AnOlderWalk_IsNotToldAgain()
    {
        _visit.Tell(At(Man, There));
        var there = Way(There, 0.05);
        string[] told = [Ways(there), Ways(Way(There, 0.05, 6, back: 4)), Ways(there)];

        Assert.That(told, Is.EqualTo(new[] { Right, "They went to the left.", "" }));
    }

    /// <summary>With several people each is told of by what tells them apart.</summary>
    [Test]
    public void OfSeveral_EachHasTheirOwnWay()
    {
        _visit.Tell(At(Man, 0.2), At(Woman, 0.7));

        Assert.That(Ways(Way(0.2, 0.05), Way(0.7, -0.05)),
            Is.EqualTo("The one in the black hoodie went to the right. The one in the red dress went to the left."));
    }

    /// <summary>A box that is nobody's, or that two stand in, says nothing.</summary>
    [Test]
    public void ABoxOfNobodyOrOfTwo_IsLeftAlone()
    {
        _visit.Tell(At(Man, 0.2), At(Woman, 0.21));

        Assert.That(Ways(Way(0.7, -0.05), Way(0.2, 0.05)), Is.Empty);
    }

    /// <summary>
    /// A look that misread their clothes made somebody new of whoever stood there. Their one way is still told, as
    /// that of the one who was seen last.
    /// </summary>
    [Test]
    public void OneWhoBecameTwo_IsStillTold()
    {
        _visit.Tell(At(Woman, There));
        var from = _visit.Now;
        _visit.Tell(At(Man, There));
        double[] lefts = [There, There, There, There, 0.35, 0.25, 0.15];
        List<BoxPoint> points = [.. lefts.Select((left, at) => new BoxPoint(from.AddSeconds(at), Box(left)))];
        var newest = new SpottedBox(SpottedKind.Person, points[^1].Area, 0.9);
        var way = new SeenWay(SpottedKind.Person, newest, points[^1].At, points, MoveLegs.FindLegs(points));

        Assert.That(Ways(way), Does.EndWith("went to the left."));
    }

    /// <summary>
    /// On a busy computer the finder has a photo each three seconds alone. Two of them tell no way, and a third does.
    /// </summary>
    [TestCase(2, "")]
    [TestCase(3, "They went to the left.")]
    [TestCase(5, "They went to the left.")]
    public void AFinderThatIsLate_TellsTheWayFromTheThirdPhoto(int photos, string told)
    {
        _visit.Tell(At(Woman, 0.88));
        double[] lefts = [0.88, 0.81, 0.69, 0.58, 0.46];
        double[] seconds = [0, 1.5, 4.5, 7.5, 10.5];
        var found = lefts.Zip(seconds, (left, at) => new FoundAt(_visit.Now.AddSeconds(at), new StillFinds(
            new Spotted(1, null, [new SpottedBox(SpottedKind.Person, Box(left), 0.9)], false,
                SpotterCare.AllPieces, []), null))).Take(photos);

        Assert.That(Ways([.. SeenWays.Find(found)]), Is.EqualTo(told));
    }

    /// <summary>A car is told of as moving only when its box moved, whatever the model said of it.</summary>
    [TestCase(0.0, "")]
    [TestCase(0.06, "The car went to the right.")]
    public void ACar_MovesOnlyWithItsBox(double step, string told)
    {
        _visit.Tell(Car("parked", There));

        Assert.That(Ways(Way(There, step) with { Kind = SpottedKind.Vehicle }), Is.EqualTo(told));
    }

    /// <summary>A model that says that a parked car drives isn't believed while it stands where it stood.</summary>
    [TestCase(There, false)]
    [TestCase(0.1, true)]
    public void AParkedCar_DrivesOnlyFromItsPlace(double left, bool isTold)
    {
        _visit.Tell(Car("parked", There));

        Assert.That(_visit.Tell(Car("driving", left)), isTold ? Does.Contain("driving") : Is.Empty);
    }

    /// <summary>A person's way is never a car's that drives through the same place.</summary>
    [Test]
    public void AnotherKind_IsNotTheSameOne()
    {
        _visit.Tell(At(Man, There));

        Assert.That(Ways(Way(There, 0.05) with { Kind = SpottedKind.Vehicle }),
            Is.EqualTo("The vehicle went to the right."));
    }

    /// <summary>The Manager's scene has the way too, worked out by the program.</summary>
    [Test]
    public void TheScene_HasTheWay()
    {
        _visit.Tell(At(Man, There));
        Ways(Way(There, 0.05));

        Assert.That(_visit.Scene, Does.Contain("went to the right, from 50% to"));
    }

    /// <summary>Once two crossed, the way that was known of one is taken back, for it may be the other's.</summary>
    [Test]
    public void AWayThatCannotBeToldAnyMore_LeavesTheScene()
    {
        _visit.Tell(At(Man, There));
        Ways(Way(There, 0.05));
        Ways(Way(There, 0.05) with { Legs = [] });

        Assert.That(_visit.Scene, Does.Not.Contain("went to the right, from"));
    }

    private string Ways(params SeenWay[] ways) => _visit.TellWays(_visit.Now.AddSeconds(-6), ways);

    private static object Car(string does, double left) =>
        What("vehicle grey large", "car", does) with { Area = Box(left) };

    private static object At(string looks, double left) => Who(looks) with { Area = Box(left), IsInABox = true };

    private static ViewArea Box(double left) => new(left, 0.3, 0.1, 0.5);

    /// <summary>A box whose middle moves this far each second, and whose size and feet go with the growth.</summary>
    private static ViewArea Grown(int second, double step, double size)
    {
        var (width, height) = (0.1 * size, 0.3 * size);
        return new ViewArea(There + 0.05 + (step * second) - (width / 2), 0.4 - (height / 3), width, height);
    }

    /// <summary>A box that starts where the last look had it, and moves this far each second.</summary>
    private SeenWay Way(double left, double step, int photos = 4, int back = 0) =>
        WayOf([.. Enumerable.Range(0, photos + back)
            .Select(at => Box(left + (step * (at < photos ? at : (2 * photos) - at - 2))))]);

    private SeenWay WayOf(IReadOnlyList<ViewArea> areas)
    {
        List<BoxPoint> points = [.. areas.Select((area, at) => new BoxPoint(_visit.Now.AddSeconds(at), area))];
        var newest = new SpottedBox(SpottedKind.Person, areas[^1], 0.9);
        return new SeenWay(SpottedKind.Person, newest, points[^1].At, points, MoveLegs.FindLegs(points));
    }
}
