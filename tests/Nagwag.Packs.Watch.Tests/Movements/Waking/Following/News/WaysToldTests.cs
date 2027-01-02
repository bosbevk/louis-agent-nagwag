using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.News;

/// <summary>
/// Which way somebody went comes from the person finder's boxes alone, all the way from the Eye's photos to the chat,
/// whatever the model says of them walking or standing still.
/// </summary>
public sealed class WaysToldTests
{
    private const string StandsStill = "A person stands still on the wooden bridge.";
    private const string FacesAway = "The person stands still facing away.";

    /// <summary>The boxes win from a model that says they stand still, and the walk is told once.</summary>
    [TestCase(StandsStill, 0.1, 0.04, "They went to the right.")]
    [TestCase(FacesAway, 0.1, 0.04, "They went to the right.")]
    [TestCase(StandsStill, 0.7, -0.04, "They went to the left.")]
    public async Task AWalk_IsToldOnce_ByTheBoxes(string now, double left, double step, string told)
    {
        await using var rig = await WatchAsync(now, left);

        await WalkAsync(rig, left, step, photos: 14);

        Assert.That(NewsOf(rig), Is.EqualTo(new[] { told }));
    }

    /// <summary>
    /// The photo that goes with the way is the newest that still showed them as it was told, with the box of that very
    /// photo, and not the one of the look before.
    /// </summary>
    [Test]
    public async Task TheLineOfAWalk_HasTheNewestPhotoOfThem()
    {
        await using var walk = await WatchAsync(StandsStill, 0.1);
        var before = walk.Rig.Follow.Rig.Offered.LastOffer!.Photo;
        for (var photo = 1; photo <= 14 && NewsOf(walk).Count == 0; photo++)
        {
            var left = 0.1 + (0.04 * photo);
            await WalkAsync(walk, _ => [At(left)], photos: 1);
        }

        var offered = walk.Rig.Follow.Rig.Offered.LastOffer!;
        Assert.That(offered.Photo.CaptureSequence, Is.GreaterThan(before.CaptureSequence));
        Assert.That(offered.Marks?.Somebody.Select(mark => mark.Mark.Area),
            Is.EqualTo(new[] { walk.Finder.Boxes[0].Area }));
    }

    /// <summary>
    /// The first look is read fourteen seconds late, long after the walk, and then both are told, each once.
    /// </summary>
    [Test]
    public async Task ALateFirstLook_StillTellsTheWalk()
    {
        await using var walk = Watch(0.1);
        var isRead = new TaskCompletionSource();
        walk.Rig.Follow.ShowAfter(isRead.Task, FollowRig.AMan());
        walk.Rig.Follow.Rig.Watch.Hear(SensorsNow.Notices);
        walk.Rig.Follow.Rig.MoveAfterSeconds(3);
        await walk.Rig.UntilAskedAsync(1);

        await WalkAsync(walk, photo => [At(0.1 + (0.04 * Math.Min(photo, 10)))], photos: 28);
        var early = NewsOf(walk);
        isRead.SetResult();
        await walk.Rig.Follow.Rig.UntilAsync(() => NewsOf(walk).Any(Went), "The walk");
        await WalkAsync(walk, _ => [At(0.5)], photos: 4);

        Assert.That(early, Is.Empty);
        Assert.That(NewsOf(walk).Count(Went), Is.EqualTo(1));
        Assert.That(NewsOf(walk)[0], Does.StartWith("Somebody").Or.StartWith("A man"));

        static bool Went(string? line) => line!.Contains("They went to the right.", StringComparison.Ordinal);
    }

    /// <summary>Whoever walks out of the picture went that way, and right after that they are gone.</summary>
    [Test]
    public async Task WhoeverWalksOut_IsGoneThatWay()
    {
        await using var rig = await WatchAsync(StandsStill, 0.1);

        await WalkAsync(rig, 0.1, 0.05, photos: 8);
        rig.Rig.Follow.Show(FollowRig.Nobody);
        await WalkAsync(rig, _ => [], photos: 8);
        await rig.Rig.EndBySensorsAsync();
        await rig.Rig.Follow.Rig.UntilAsync(
            () => NewsOf(rig).Exists(line => line!.Contains("gone", StringComparison.Ordinal)), "They are gone");

        // A look that was under way as they went may leave a maybe, which has a line of its own.
        Assert.That(NewsOf(rig).Where(line => line!.StartsWith("They", StringComparison.Ordinal)),
            Is.EqualTo(new[] { "They went to the right.", "They are gone." }));
    }

    /// <summary>With boxes that stay or sway nothing is told, and neither are the model's words.</summary>
    [TestCase(StandsStill)]
    [TestCase(FacesAway)]
    [TestCase("The person walks to the left.")]
    public async Task WithoutAWalk_NothingIsTold(string now)
    {
        await using var rig = await WatchAsync(now, 0.1);

        await WalkAsync(rig, 0.1, 0.001, photos: 14);

        Assert.That(NewsOf(rig), Is.Empty);
        Assert.That(rig.Rig.Follow.Story.TellStory(), Does.Not.Contain("walk").And.Not.Contain("stands still"));
    }

    /// <summary>
    /// Too few boxes say nothing, and they are kept until the photos after them tell the way, also when the Eye lost
    /// some in between.
    /// </summary>
    [TestCase(0)]
    [TestCase(4)]
    public async Task WithTooFewPhotos_TheNextOnesTellIt(int missing)
    {
        await using var rig = await WatchAsync(StandsStill, 0.1);

        await WalkAsync(rig, 0.1, 0.04, photos: 1);
        var early = NewsOf(rig);
        if (missing > 0) await rig.Rig.PassAsync(() => rig.Rig.Queue.Miss(missing, GapReason.Heat));
        await WalkAsync(rig, 0.14, 0.04, photos: 8);

        Assert.That(early, Is.Empty);
        Assert.That(NewsOf(rig), Is.EqualTo(new[] { "They went to the right." }));
    }

    /// <summary>Of two who cross nobody can say who is who, so no way is told of either.</summary>
    [Test]
    public async Task TwoWhoCross_AreNotToldOf()
    {
        await using var rig = await WatchAsync(StandsStill, 0.3);

        await WalkAsync(rig, photo => [At(0.3 + (0.04 * photo)), At(0.45 - (0.04 * photo))], photos: 10);

        Assert.That(NewsOf(rig).Where(line => line!.Contains("went", StringComparison.Ordinal)), Is.Empty);
    }

    private static List<string?> NewsOf(Walk walk) => [.. walk.Rig.Follow.Steps.Skip(walk.Told)];

    /// <summary>The Eye's photos come with a box that moves this far from one to the next.</summary>
    private static Task WalkAsync(Walk walk, double left, double step, int photos) =>
        WalkAsync(walk, photo => [At(left + (step * photo))], photos);

    private static async Task WalkAsync(Walk walk, Func<int, SpottedBox[]> boxes, int photos)
    {
        for (var photo = 1; photo <= photos; photo++)
        {
            walk.Finder.Boxes = boxes(photo);
            await walk.Rig.TakeAsync(1);
            // The finder looks beside the stream, so it gets the time to see this very place.
            await Task.Delay(TimeSpan.FromMilliseconds(20));
        }

        await Task.Delay(TimeSpan.FromMilliseconds(200));
    }

    /// <summary>A man was told of in this place, and each packet is then read as these words.</summary>
    private static async Task<Walk> WatchAsync(string now, double left)
    {
        var walk = Watch(left);
        walk.Rig.Follow.Show(FollowRig.AMan());
        await walk.Rig.MoveAsync();
        walk.Rig.Follow.Show($$"""{"people":1,"steps":[],"now":"{{now}}","seen":"clear"}""");
        return walk with { Told = walk.Rig.Follow.Steps.Count };
    }

    /// <summary>A watch in which nothing moved yet, whose finder sees somebody in this place.</summary>
    private static Walk Watch(double left)
    {
        PretendSpotter finder = null!;
        var rig = new StreamRig(judge: awake =>
        {
            finder = new PretendSpotter(awake.Clock) { Boxes = [At(left)] };
            var book = new StillBook(finder, new LocalTracker(new TrackLimits(), awake.Clock));
            return new PhotoJudge(book, SpotLimits.Default, new AwakeLog(awake.Log), awake.Clock);
        });
        return new Walk(rig, finder, 0);
    }

    private static SpottedBox At(double left) => JudgeRig.Person with { Area = new ViewArea(left, 0.3, 0.2, 0.6) };

    /// <summary>A watch, its finder, and how many lines were told before the walk.</summary>
    private sealed record Walk(StreamRig Rig, PretendSpotter Finder, int Told) : IAsyncDisposable
    {
        /// <summary>Lets the watch go.</summary>
        public ValueTask DisposeAsync() => Rig.DisposeAsync();
    }
}
