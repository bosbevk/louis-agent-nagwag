using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Looks;

/// <summary>Which cars of a photo weren't there in the look before, by the finder's boxes.</summary>
public sealed class VehiclesBeforeTests
{
    private const string Ahead = "Taken at 2027-01-01T11:12:00Z, facing pan 0 and tilt 0 degrees.";
    private static readonly ViewArea Near = new(0.3, 0.3, 0.5, 0.6);
    private static readonly ViewArea Far = new(0.45, 0.35, 0.1, 0.08);

    /// <summary>A camera that turned has other things in view, so what it shows then is no news.</summary>
    [TestCase("Taken at 2027-01-01T11:20:00Z, facing pan 0.4 and tilt 0 degrees.", true)]
    [TestCase("Taken at 2027-01-01T11:20:00Z, facing pan -30.5 and tilt 0 degrees.", false)]
    [TestCase("Taken at 2027-01-01T11:20:00Z, facing pan 0 and tilt 12 degrees.", false)]
    [TestCase("", true)]
    public void AfterTheCameraTurned_NoCarCame(string said, bool hasCome)
    {
        var before = new VehiclesBefore();
        Look(before, Ahead, []);

        Assert.That(Look(before, said, [Near], StorySpot.Middle), Is.EqualTo(new[] { hasCome }));
        Assert.That(Look(before, said, [Near], StorySpot.Middle), Is.EqualTo(new[] { false }));
    }

    /// <summary>A car that stops in front of a small one far off is another, though it covers that one.</summary>
    [Test]
    public void ACarInFrontOfOneFarOff_HasCome()
    {
        var before = new VehiclesBefore();
        Look(before, Ahead, [Far], StorySpot.Middle);

        Assert.That(Look(before, Ahead, [Near], StorySpot.Middle), Is.EqualTo(new[] { true }));
    }

    /// <summary>With one car that came, no more than one of those described is told of.</summary>
    [Test]
    public void OneThatCame_IsToldOfAsOne()
    {
        var before = new VehiclesBefore();
        Look(before, Ahead, []);

        Assert.That(Look(before, Ahead, [Near], StorySpot.Middle, StorySpot.Right), Is.EqualTo(new[] { true, false }));
    }

    private static bool[] Look(VehiclesBefore before, string said, ViewArea[] found, params StorySpot[] spots)
    {
        var story = new StoryReading(0, false, [],
            [.. spots.Select(spot => What("vehicle grey large", "sedan", "stands") with { Spot = spot })], "", "");
        var boxes = found.Select(area => new SpottedBox(SpottedKind.Vehicle, area, 0.9)).ToList();
        var answer = new Spotted(1, null, [], CallsForALook: false, SpotterCare.AllPieces, []) { Vehicles = boxes };
        var finds = new StillFinds(answer, null);
        var marked = before.MarkNew(story, spots.Length, new EyePhoto(new byte[] { 1 }, said), finds);
        return [.. marked.Others.Select(other => other.HasCome)];
    }
}
