using System.Globalization;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Newest;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Told.Seen;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Newest;

/// <summary>"Is anybody there now?" while the model still reads: the finder's newest photo has the answer.</summary>
public sealed class FoundNowTests
{
    private const double AtTheLeft = 0.13;

    private PretendSpotter _finder = null!;

    /// <summary>
    /// As an event had it: the newest look showed nobody, and somebody came since whose photo is read only after they
    /// went. They are there as it is asked, by no name that isn't known, and not once the newest photo is without them.
    /// </summary>
    [Test]
    public async Task WhoCameSinceTheLastLook_IsThereUntilAPhotoIsWithoutThem()
    {
        await using var rig = Open();
        var notes = NotesOf(rig);
        rig.Follow.Show(FollowRig.Nobody);
        await rig.MoveAsync();
        await PassAsync(rig, 4);
        var before = notes.TakeNew().SeenNow;
        foreach (var left in new[] { 0.82, 0.66, 0.55, 0.51, 0.47, 0.47 }) await PassAsync(rig, 4, left);

        var (asked, lately, there) = (notes.TakeNew(), notes.TellShownLately(), notes.TellSeen());
        await PassAsync(rig, 6);

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.Empty);
            Assert.That(asked.SeenNow, Does.Match(@"^Somebody was there at \d\d:\d\d:\d\d, in the middle\.$"));
            Assert.That(AgeOf(asked.SeenNow, rig), Is.LessThanOrEqualTo(4));
            Assert.That(lately, Is.EqualTo(asked.SeenNow));
            Assert.That(there, Is.EqualTo(new SeenLately(asked.SeenNow, "", IsGone: false)));
            Assert.That(notes.TellSeen(), Is.EqualTo(new SeenLately("", asked.SeenNow, IsGone: true)));
            Assert.That((notes.TakeNew().SeenNow, notes.TellShownLately()), Is.EqualTo(("", "")));
        });
    }

    /// <summary>Somebody whom a look knows keeps their clothes for as long as the boxes lead on from there.</summary>
    [Test]
    public async Task WhomALookKnows_IsToldByTheirClothes()
    {
        await using var rig = Open();
        var notes = NotesOf(rig);
        _finder.Boxes = At(AtTheLeft);
        rig.Follow.Show(FollowRig.AMan());
        await rig.MoveAsync();
        await PassAsync(rig, 6, AtTheLeft);

        Assert.That(notes.TakeNew().SeenNow, Does.Contain("black hoodie was there at"));
    }

    private StreamRig Open() => new(judge: awake =>
    {
        _finder = new PretendSpotter(awake.Clock) { Boxes = [] };
        var book = new StillBook(_finder, new LocalTracker(new TrackLimits(), awake.Clock));
        return new PhotoJudge(book, SpotLimits.Default, new AwakeLog(awake.Log), awake.Clock);
    });

    private static WatchNotes NotesOf(StreamRig rig)
    {
        var notes = new WatchNotes(rig.Follow.Rig.Clock) { Story = () => rig.Follow.Story.Newest };
        notes.Found = () => FoundNow.In(rig.Follow.Story, at => notes.TimeOfStill(at));
        return notes;
    }

    private async Task PassAsync(StreamRig rig, int photos, double? left = null)
    {
        _finder.Boxes = At(left);
        for (var photo = 0; photo < photos; photo++)
        {
            await rig.TakeAsync(1);
            await Task.Delay(TimeSpan.FromMilliseconds(20));
        }
    }

    private static SpottedBox[] At(double? left) => left is { } at
        ? [JudgeRig.Person with { Area = new ViewArea(at, 0.38, 0.09, 0.5) }]
        : [];

    private static double AgeOf(string seen, StreamRig rig) =>
        (rig.Follow.Rig.Clock.GetLocalNow().TimeOfDay -
         TimeSpan.Parse(seen.Split(" at ")[1][..8], CultureInfo.InvariantCulture)).TotalSeconds;
}
