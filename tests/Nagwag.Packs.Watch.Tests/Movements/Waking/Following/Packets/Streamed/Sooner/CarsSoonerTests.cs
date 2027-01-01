using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed.Sooner;

/// <summary>A car the finder has in a photo of the stream is looked at at once, or told of by its boxes.</summary>
public sealed class CarsSoonerTests
{
    private PretendSpotter _finder = null!;

    /// <summary>With no look due for long, a car that came gets one at once, and one that stays gets no more.</summary>
    [Test]
    public async Task ACarThatCame_IsLookedAtAtOnce()
    {
        await using var rig = await EmptyYardAsync();

        Show(0.4);
        await TakeAsync(rig, 8);
        await rig.Follow.Rig.UntilAsync(() => CountLooks(rig) == 2, "The look at the car");
        await TakeAsync(rig, 8);

        Assert.That(CountLooks(rig), Is.EqualTo(2));
    }

    /// <summary>A car that no look ever shows is told of once by where its boxes went.</summary>
    [Test]
    public async Task ACarThatDrovePast_IsToldOnce()
    {
        await using var rig = await EmptyYardAsync();

        foreach (var left in new[] { 0.64, 0.48, 0.31, 0.15 })
        {
            Show(left);
            await TakeAsync(rig, 2);
        }

        Show();
        await TakeAsync(rig, 6);

        Assert.That(rig.Follow.Steps, Is.EqualTo(new[] { "The car went to the left." }));
    }

    /// <summary>A watch in which the first look found nobody and nothing, and no model ever describes a car.</summary>
    private async Task<StreamRig> EmptyYardAsync()
    {
        var rig = new StreamRig(judge: awake =>
        {
            _finder = new PretendSpotter(awake.Clock);
            var book = new StillBook(_finder, new LocalTracker(new TrackLimits(), awake.Clock));
            return new PhotoJudge(book, SpotLimits.Default, new AwakeLog(awake.Log), awake.Clock);
        }, asksHands: false);
        Show();
        rig.Follow.Show(FollowRig.Nobody);
        rig.Follow.ShowCount(0);
        rig.Follow.Rig.Watch.Hear(SensorsNow.Notices);
        rig.Follow.Rig.Move();
        await rig.Follow.UntilEndedAsync("nothing new", 1);
        return rig;
    }

    /// <summary>From now on the finder has a car here, or none.</summary>
    private void Show(params double[] lefts)
    {
        ViewArea[] areas = [.. lefts.Select(left => new ViewArea(left, 0.6, 0.33, 0.37))];
        _finder.Vehicles = [.. areas.Select(area => new SpottedBox(SpottedKind.Vehicle, area, 0.96) { Name = "car" })];
        _finder.Things = [.. areas.Select(area => new SpottedThing(ThingKind.Car, area, 0.96))];
    }

    private static int CountLooks(StreamRig rig) => rig.Follow.Reader.Asks.Count(ask => ask.IsACount);

    private static async Task TakeAsync(StreamRig rig, int photos)
    {
        for (var photo = 0; photo < photos; photo++)
        {
            await rig.TakeAsync(1);
            // The finder has a thread of its own, and passes over a photo while it looks at another.
            await Task.Delay(TimeSpan.FromMilliseconds(20));
        }
    }
}
