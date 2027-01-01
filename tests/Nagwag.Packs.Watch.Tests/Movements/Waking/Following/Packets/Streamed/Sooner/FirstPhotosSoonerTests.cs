using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos.Streaming;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed.Sooner;

/// <summary>
/// The Eye's camera takes a while to open for a photo every half second. So it is asked to as soon as the movement's
/// single photo is asked for, and takes that one first.
/// </summary>
public sealed class FirstPhotosSoonerTests
{
    private static readonly TimeSpan HalfSecond = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// The single photo is still on its way, and the Eye already takes the others. All of them are stored once it is
    /// here.
    /// </summary>
    [Test]
    public async Task WhileTheSinglePhotoIsTaken_TheEyeIsAskedForTheOthers()
    {
        await using var rig = Rig();
        var (disk, clock) = (StreamedStoringTests.KeepIn(rig), rig.Follow.Rig.Clock);
        rig.Follow.Camera.StillTakes = 4 * HalfSecond;
        Move(rig);
        await rig.Follow.Rig.UntilAsync(() => rig.Queue.Asks > 0, "The ask for the other photos");
        var stored = disk.Kept.Count;
        for (var photo = 0; photo < 4; photo++)
        {
            clock.Advance(HalfSecond);
            rig.Queue.Take();
        }

        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Story.Pace.Burst is not null, "The stream");
        await rig.TakeAsync(1);

        Assert.That((stored, disk.Kept.Count), Is.EqualTo((0, 6)), "the single one, the four beside it and one after");
    }

    /// <summary>An opening that came first would have the single photo wait for it.</summary>
    [Test]
    public async Task BeforeTheSinglePhotoIsAskedFor_TheEyeIsntAsked()
    {
        await using var rig = Rig();
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var isWaiting = false;
        rig.Follow.Camera.StillTakes = HalfSecond;
        rig.Follow.Rig.BeforeTheEyeAnswers = () =>
        {
            isWaiting = true;
            return release.Task;
        };
        Move(rig);
        await rig.Follow.Rig.UntilAsync(() => isWaiting, "The look at the Eye");
        // An ask that wrongly comes first comes within this.
        await Task.Delay(TimeSpan.FromMilliseconds(50));
        var before = (rig.Follow.Camera.Asks, rig.Queue.Opened);
        release.SetResult();
        await rig.Follow.Rig.UntilAsync(() => rig.Queue.Asks > 0, "The ask for the other photos");

        Assert.That((before, rig.Follow.Camera.Asks), Is.EqualTo(((0, 0), 1)));
    }

    /// <summary>
    /// An Eye that says no, or a line that is lost, costs no photo: the stream asks for itself once the single one is
    /// here.
    /// </summary>
    [Test]
    public async Task WhenThatAskFails_NoPhotoIsLost([Values] bool isCut)
    {
        await using var rig = Rig();
        var disk = StreamedStoringTests.KeepIn(rig);
        rig.Follow.Camera.StillTakes = HalfSecond;
        if (isCut) rig.Queue.IsCut = true;
        else rig.Queue.Says = StreamTrouble.NotAllowed;
        Move(rig);
        await rig.Follow.Rig.UntilAsync(() => rig.Queue.Opened > 0, "The ask for the other photos");
        (rig.Queue.IsCut, rig.Queue.Says) = (false, null);
        rig.Follow.Rig.Clock.Advance(HalfSecond);
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Story.Pace.Burst is not null, "The stream");
        await rig.TakeAsync(2);

        Assert.That((disk.Kept.Count, rig.Follow.Rig.Singles.Count), Is.EqualTo((3, 0)));
    }

    /// <summary>One whose reader sees nobody, so only the photos count.</summary>
    private static StreamRig Rig()
    {
        var rig = new StreamRig();
        rig.Follow.Show(FollowRig.Nobody);
        return rig;
    }

    /// <summary>Something moves, and nobody waits for the look.</summary>
    private static void Move(StreamRig rig)
    {
        rig.Follow.Rig.Watch.Hear(SensorsNow.Notices);
        rig.Follow.Rig.MoveAfterSeconds(3);
    }
}
