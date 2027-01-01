using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Ways;

/// <summary>
/// A car that no look showed is told of by its boxes alone. They are those of an event kept on 1 January 2027, in
/// which a car drove past between two looks and nothing was told.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class PassingCarsTests
{
    private static readonly double[] Passes = [0.64, 0.48, 0.31, 0.15];

    private readonly PlayedVisit _visit = new();

    /// <summary>It is told once, however often the boxes are asked again as more photos come.</summary>
    [Test]
    public void ACarNoLookShowed_IsToldOnce()
    {
        _visit.Tell();

        string[] told = [Ways(Passes[..2]), Ways(Passes[..3]), Ways(Passes), Ways(Passes)];

        Assert.That(told, Is.EqualTo(new[] { "", "The car went to the left.", "", "" }));
    }

    /// <summary>A look that shows it after that doesn't have its way told again.</summary>
    [Test]
    public void ACarALookShowsLater_HasItsWayToldOnce()
    {
        _visit.Tell();
        Ways(Passes[..3]);
        _visit.Tell();
        _visit.Tell(What("vehicle grey large", "car", "driving") with { Area = Box(Passes[2]) });

        Assert.That(Ways(Passes), Is.Empty);
    }

    /// <summary>One that stands still is no news, whether a look knows it or not.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public void ACarThatStands_IsNoNews(bool isKnown)
    {
        _visit.Tell(isKnown ? [What("vehicle grey large", "car", "parked") with { Area = Box(0.31) }] : []);

        Assert.That(Ways(0.31, 0.32, 0.31, 0.31), Is.Empty);
    }

    /// <summary>
    /// A reader that calls a car parked isn't believed while its boxes move, and is once they stay.
    /// </summary>
    [TestCase(0.15, false)]
    [TestCase(0.31, true)]
    public void ACarWhoseBoxesMove_IsNeverToldAsParked(double last, bool isParked)
    {
        _visit.Tell();
        Ways(isParked ? [.. Passes[..3], last, last, last] : Passes);

        var told = _visit.Tell(Comes(last, "parked near the gate"));

        Assert.That(told, isParked ? Does.Contain("parked") : Does.Not.Contain("parked"));
    }

    /// <summary>
    /// A car that came and has one box so far is told of by where it is. That it stands or is parked waits for boxes
    /// that stay.
    /// </summary>
    [TestCase("stands")]
    [TestCase("parked")]
    public void ACarWithOneBox_IsNotToldAsStanding(string does)
    {
        _visit.Tell();
        Ways(Passes[0]);

        Assert.That(_visit.Tell(Comes(Passes[0], does)), Is.EqualTo("A grey car is on the left."));
    }

    /// <summary>
    /// The look at its first box is read when its way is known. Then the way alone is told, once, whether or not it
    /// was told before.
    /// </summary>
    [TestCase(true, "")]
    [TestCase(false, "The car went to the left.")]
    public void ACarWhoseWayIsKnown_IsToldByThatAlone(bool isTold, string expected)
    {
        _visit.See();
        if (isTold) Ways(Passes);
        else _visit.NoteWays([.. SeenWays.Find(Photos(Passes, first: 3))]);

        var told = _visit.Tell(Comes(Passes[0], "stands"));

        Assert.That(told, Is.EqualTo(expected));
    }

    /// <summary>It is the same when the boxes tell its way after the look and before the line.</summary>
    [Test]
    public void ACarWhoseWayComesBeforeItsLine_IsToldByThatAlone()
    {
        _visit.See();
        _visit.See(new StoryReading(0, false, [], [Comes(Passes[0], "stands")], "", ""), isTold: false);

        Assert.That(Ways(Passes), Is.EqualTo("The car went to the left."));
    }

    /// <summary>A person no look showed isn't told of by a box alone.</summary>
    [Test]
    public void APersonNoLookShowed_IsNotTold()
    {
        _visit.Tell();
        var ways = SeenWays.Find(Photos(Passes, first: 3)).Select(way => way with { Kind = SpottedKind.Person });

        Assert.That(_visit.TellWays(_visit.Now.AddSeconds(-6), [.. ways]), Is.Empty);
    }

    private string Ways(params double[] lefts) =>
        _visit.TellWays(_visit.Now.AddSeconds(-6), [.. SeenWays.Find(Photos(lefts, first: 3))]);

    /// <summary>A car that a look shows where none was.</summary>
    private static StoryOther Comes(double left, string does) => What("vehicle grey large", "car", does) with
    {
        Area = Box(left),
        Proof = VehicleProof.Found,
        HasCome = true
    };

    /// <summary>The photos the finder looked at, three seconds apart, the first as the second look's.</summary>
    private static IEnumerable<FoundAt> Photos(double[] lefts, int first) => lefts.Select((left, at) =>
    {
        var takenAt = new DateTimeOffset(2026, 12, 28, 14, 0, 0, TimeSpan.Zero).AddSeconds(first + (3 * at));
        var answer = new Spotted(at, takenAt, [], CallsForALook: false, SpotterCare.AllPieces, [])
        {
            Vehicles = [],
            Things = [new SpottedThing(ThingKind.Car, Box(left), 0.96)]
        };
        return new FoundAt(takenAt, new StillFinds(answer, null));
    });

    private static ViewArea Box(double left) => new(left, 0.6, 0.33, 0.37);
}
