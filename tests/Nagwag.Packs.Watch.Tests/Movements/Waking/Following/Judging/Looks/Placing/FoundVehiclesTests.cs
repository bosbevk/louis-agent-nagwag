using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Looks.Placing;

/// <summary>A model takes a gate for a vehicle, so only what the finder found too is one.</summary>
public sealed class FoundVehiclesTests
{
    private static readonly ViewArea AtTheLeft = new(0.05, 0.3, 0.2, 0.4);
    private static readonly ViewArea AtTheRight = new(0.75, 0.3, 0.2, 0.4);

    /// <summary>The gate goes, with its mark, and the fence and the cat beside it stay.</summary>
    [Test]
    public void AGateTheFinderLookedForInVain_IsNoVehicle()
    {
        var gate = What("vehicle orange small", "") with { Area = AtTheLeft };
        var (fence, cat) = (What("thing orange large", "orange fence"), What("cat white small", "white cat"));
        var story = Story(gate, fence, cat) with
        {
            Marks = new PhotoMarks(
            [
                new PhotoMark(AtTheLeft, MarkKind.Vehicle, "vehicle", "", null),
                new PhotoMark(AtTheRight, MarkKind.Animal, "cat", "", null)
            ], 0)
        };

        var borneOut = new FoundVehicles([]).BearOut(story, Looked());

        Assert.That(borneOut.Others, Is.EqualTo(new[] { fence, cat }));
        Assert.That(borneOut.Marks!.Marks.Single().Kind, Is.EqualTo(MarkKind.Animal));
    }

    /// <summary>A model is often wrong about the place, so for its only vehicle one anywhere will do.</summary>
    [Test]
    public void TheOnlyVehicle_IsBorneOutByOneAnywhere() => Assert.That(
        new FoundVehicles([]).BearOut(Story(What("vehicle blue large", "van")), Looked(AtTheRight)).Others.Single()
            .Proof,
        Is.EqualTo(VehicleProof.Found));

    /// <summary>Of two vehicles, one parked car bears out the one where it stands, and not the gate.</summary>
    [Test]
    public void OfTwo_OnlyTheOneInItsPlaceIsBorneOut()
    {
        var car = What("vehicle blue large", "car") with { Spot = StorySpot.Right };

        var borneOut = new FoundVehicles([]).BearOut(Story(What("vehicle orange small", ""), car), Looked(AtTheRight));

        Assert.That(borneOut.Others.Single().Name, Is.EqualTo("car"));
    }

    /// <summary>A finder that didn't answer leaves a maybe; one that looks for no vehicles changes nothing.</summary>
    [TestCase(false, VehicleProof.NotLooked)]
    [TestCase(true, VehicleProof.NoneLooks)]
    public void WithNoAnswerAboutVehicles_ItStays(bool hasLooked, VehicleProof proof)
    {
        var finds = hasLooked ? Looked() with { Answer = Answer(null) } : null;

        var borneOut = new FoundVehicles([]).BearOut(Story(What("vehicle orange small", "")), finds);

        Assert.That(borneOut.Others.Single().Proof, Is.EqualTo(proof));
    }

    /// <summary>A car of before that the finder misses once is still there.</summary>
    [Test]
    public void AKnownCar_StaysWhenTheFinderMissesIt()
    {
        var car = What("vehicle blue large", "car");
        var listed = new ListedOther(1, OtherKind.Vehicle, "car", car.Colour, car.Size);

        var borneOut = new FoundVehicles([listed]).BearOut(Story(car with { Like = 1 }), Looked());

        Assert.That(borneOut.Others, Has.Count.EqualTo(1));
    }

    private static StoryReading Story(params StoryOther[] others) => new(0, false, [], others, "", "");

    private static StillFinds Looked(params ViewArea[] vehicles) => new(
        Answer([.. vehicles.Select(area => new SpottedBox(SpottedKind.Vehicle, area, 0.8))]), Tracks: null);

    private static Spotted Answer(IReadOnlyList<SpottedBox>? vehicles) =>
        new(1, DateTimeOffset.UnixEpoch, [], CallsForALook: false, SpotterCare.AllPieces, []) { Vehicles = vehicles };
}
