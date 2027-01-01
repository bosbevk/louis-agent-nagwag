using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways;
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

        var told = _visit.Tell(What("vehicle grey large", "car", "parked near the gate") with
        {
            Area = Box(last),
            Proof = VehicleProof.Found,
            HasCome = true
        });

        Assert.That(told, isParked ? Does.Contain("parked") : Does.Contain("car").And.Not.Contain("parked"));
    }

    /// <summary>A person no look showed isn't told of by a box alone.</summary>
    [Test]
    public void APersonNoLookShowed_IsNotTold()
    {
        _visit.Tell();
        var ways = SeenWays.Find(Photos(Passes)).Select(way => way with { Kind = SpottedKind.Person });

        Assert.That(_visit.TellWays(_visit.Now.AddSeconds(-6), [.. ways]), Is.Empty);
    }

    private string Ways(params double[] lefts) =>
        _visit.TellWays(_visit.Now.AddSeconds(-6), [.. SeenWays.Find(Photos(lefts))]);

    /// <summary>The photos the finder looked at, three seconds apart.</summary>
    private static IEnumerable<FoundAt> Photos(double[] lefts) => lefts.Select((left, at) =>
    {
        var takenAt = new DateTimeOffset(2026, 12, 28, 14, 0, 1, TimeSpan.Zero).AddSeconds(3 * at);
        var answer = new Spotted(at, takenAt, [], CallsForALook: false, SpotterCare.AllPieces, [])
        {
            Vehicles = [],
            Things = [new SpottedThing(ThingKind.Car, Box(left), 0.96)]
        };
        return new FoundAt(takenAt, new StillFinds(answer, null));
    });

    private static ViewArea Box(double left) => new(left, 0.6, 0.33, 0.37);
}
