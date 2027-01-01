using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed;

/// <summary>
/// Somebody comes just after the last one left. Once its camera closes the Eye lets it rest, so the watch has it go on
/// as soon as a sensor notices something, and doesn't first wait for a look.
/// </summary>
public sealed class ComesRightAfterTests
{
    /// <summary>
    /// The turn before still lasts, so no look has begun. What the Eye takes meanwhile is stored once one has.
    /// </summary>
    [Test]
    public async Task BeforeTheCameraCloses_ThePhotosGoOn_WithoutALook()
    {
        await using var rig = await OverAsync();
        var disk = StreamedStoringTests.KeepIn(rig);
        var (asks, clock) = (rig.Queue.Asks, rig.Follow.Rig.Clock);

        rig.Follow.Rig.Watch.Hear(SensorsNow.Notices);
        await rig.Follow.Rig.UntilAsync(() => rig.Queue.Asks > asks, "The ask for the camera to go on");
        var looks = rig.Follow.Camera.Asks;
        for (var photo = 0; photo < 4; photo++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(500));
            rig.Queue.Take();
        }

        rig.Follow.Rig.MoveAfterSeconds(3);
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Story.Pace.Burst is not null, "The next stream");
        await rig.TakeAsync(1);

        Assert.That((looks, disk.Kept.Count), Is.EqualTo((1, 6)), "a look, the four before it and one after it");
    }

    /// <summary>
    /// A camera that has closed isn't opened by a sign alone, and nothing is asked in quiet or while nobody moves.
    /// </summary>
    [TestCase((int)SensorsNow.Notices, 10, false)]
    [TestCase((int)SensorsNow.Notices, 0, true)]
    [TestCase((int)SensorsNow.Nothing, 0, false)]
    [TestCase((int)SensorsNow.Out, 0, false)]
    public async Task OtherwiseTheEyeIsntAsked(int sensors, int secondsLater, bool isQuiet)
    {
        await using var rig = await OverAsync();
        var (asks, opened) = (rig.Queue.Asks, rig.Queue.Opened);
        rig.Follow.Rig.Clock.Advance(TimeSpan.FromSeconds(secondsLater));
        if (isQuiet) rig.Follow.Rig.Watch.SetQuiet(true);

        rig.Follow.Rig.Watch.Hear((SensorsNow)sensors);
        // An ask that wrongly follows comes within this.
        await Task.Delay(TimeSpan.FromMilliseconds(50));

        Assert.That((rig.Queue.Asks, rig.Queue.Opened), Is.EqualTo((asks, opened)));
    }

    /// <summary>One whose first movement is over, so its photos have ended and its camera closes soon.</summary>
    private static async Task<StreamRig> OverAsync()
    {
        var rig = new StreamRig();
        rig.Follow.Show(FollowRig.Nobody);
        await rig.MoveAsync();
        await rig.TakeAsync(2);
        await rig.EndBySensorsAsync();
        return rig;
    }
}
