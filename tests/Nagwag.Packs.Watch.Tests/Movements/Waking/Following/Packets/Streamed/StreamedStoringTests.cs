using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Tests.Movements.Keeping;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed;

/// <summary>
/// No photo the Eye took for the watch gets lost unseen: each is stored whatever the models do, and what is lost is
/// told.
/// </summary>
public sealed class StreamedStoringTests
{
    /// <summary>A photo has to be on the disk before the person finder is asked about it.</summary>
    [Test]
    public async Task AStreamedPhoto_IsStored_BeforeTheFinderLooks()
    {
        var looks = 0;
        var finder = new DesktopPacketInput(Checkpoints: 3, TimeSpan.FromMinutes(5), (_, _) =>
        {
            Interlocked.Increment(ref looks);
            return Task.FromResult(VisitSubject.Person);
        });
        await using var rig = new StreamRig(detector: finder);
        var (disk, clock) = (KeepIn(rig), rig.Follow.Rig.Clock);
        var written = new TaskCompletionSource<LossCause?>(TaskCreationOptions.RunContinuationsAsynchronously);
        await rig.MoveAsync();
        var (stored, before) = (disk.Kept.Count, looks);
        disk.Write = () => written.Task;

        // The photo comes in that pause. With one in the queue's first read, the pause would come only once the watch
        // no longer waits for the slow disk, and the finder may look by then.
        await rig.Follow.Rig.UntilAsync(() => clock.Runs(TimeSpan.FromMilliseconds(500)), "The queue's pause");
        rig.Queue.Take();
        clock.Advance(TimeSpan.FromMilliseconds(500));
        await rig.Follow.Rig.UntilAsync(() => disk.Kept.Count > stored, "The write");
        await Task.Delay(50);
        var whileItWrote = looks;
        written.SetResult(null);
        await rig.Follow.Rig.UntilAsync(() => looks > before, "The finder's look");

        Assert.That(whileItWrote, Is.EqualTo(before));
    }

    /// <summary>
    /// A new movement gets its photos while a model still reads those of the one before, and their packets are read
    /// after each other.
    /// </summary>
    [Test]
    public async Task ANewMovement_HasPhotos_WhileAModelStillReadsTheLast()
    {
        await using var rig = new StreamRig();
        var disk = KeepIn(rig);
        var release = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        rig.Follow.ShowInTurn(Nobody, () => release.Task, Nobody, Sits);
        await rig.MoveAsync();
        await rig.TakeAsync(7);
        await rig.UntilAskedAsync(2);
        await rig.EndBySensorsAsync();
        var stored = disk.Kept.Count;

        rig.Follow.Rig.Watch.Hear(SensorsNow.Notices);
        rig.Follow.Rig.MoveAfterSeconds(3);
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Story.Pace.Burst is not null, "The next stream");
        await rig.TakeAsync(7);
        // The new movement's own look has asked too by then.
        await rig.UntilAskedAsync(3);
        var (more, asks) = (disk.Kept.Count - stored, rig.Follow.Reader.Asks.Count);
        release.SetResult(PacketBurstRig.Sits);
        await rig.UntilReadAsync(2);

        Assert.That((more, asks), Is.EqualTo((8, 3)), "a look and seven photos, and no second packet beside the first");
    }

    /// <summary>
    /// Sensors that can't be heard for a moment say nothing about the movement, so the photos go on. Only sensors that
    /// are heard to be quiet end them.
    /// </summary>
    [Test]
    public async Task SensorsThatCannotBeHeard_DoNotEndThePhotos()
    {
        await using var rig = new StreamRig();
        rig.Follow.ShowInTurn(Nobody, Sits, Sits, Sits);
        await rig.MoveAsync();
        await rig.Follow.Rig.UntilAsync(() => rig.Queue.Opened > 0, "The first photos of the stream");
        rig.Follow.Rig.Watch.Hear(SensorsNow.Out);
        await rig.TakeAsync(12);

        Assert.That(rig.Follow.Story.Pace.Burst, Is.Not.Null);
    }

    /// <summary>
    /// With no money for another read, and when another visit begins, the photos the Eye has already are stored all the
    /// same.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task WhenNothingMoreIsRead_WhatTheEyeHasIsStoredStill(bool isAnotherVisit)
    {
        var why = isAnotherVisit ? PacketEnd.AnotherVisit : PacketEnd.NoMoney;
        await using var rig = new StreamRig();
        var disk = KeepIn(rig);
        rig.Follow.ShowInTurn(Nobody, Sits);
        await rig.MoveAsync();
        await rig.TakeAsync(3);
        rig.Queue.Take(6);
        rig.Follow.Story.Pace.Burst!.Stop(why);
        await rig.PassUntilOverAsync();

        Assert.That((disk.Kept.Count, rig.Follow.Rig.Passed.Losses.Count), Is.EqualTo((10,
            new PhotoCount(10, 0, null, false))));
    }

    /// <summary>
    /// A packet that waited while the model read another is let go at the end. Its photos are kept and not looked at,
    /// but for those the packets before and after it have too.
    /// </summary>
    [Test]
    public async Task PhotosOfAPacketThatIsLetGo_AreCountedAsNotLookedAt()
    {
        await using var rig = new StreamRig();
        var disk = KeepIn(rig);
        var release = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        rig.Follow.ShowInTurn(Nobody, () => release.Task, Sits);
        await rig.MoveAsync();
        await rig.TakeAsync(7);
        await rig.UntilAskedAsync(2);
        await rig.TakeAsync(12);
        var before = rig.Follow.Rig.Passed.Count;
        await rig.EndBySensorsAsync();
        release.SetResult(PacketBurstRig.Sits);
        await rig.UntilEndsAsync(1);

        var after = rig.Follow.Rig.Passed.Count;
        Assert.That((before.NotLooked, after.NotLooked), Is.EqualTo((0L, 5L)));
        Assert.That(after.Taken, Is.EqualTo(disk.Kept.Count));
    }

    /// <summary>
    /// What the Eye lost is told once for each reason when the movement is over, and none of the camera's opening is.
    /// </summary>
    [Test]
    public async Task WhatTheEyeLost_IsToldOnce_WhenTheMovementIsOver()
    {
        await using var rig = new StreamRig();
        rig.Follow.ShowInTurn(Nobody, Sits, Sits);
        await rig.MoveAsync();
        await rig.PassAsync(() => rig.Queue.Miss(2, GapReason.CameraClosed));
        await rig.TakeAsync(2);
        await rig.PassAsync(() => rig.Queue.Miss(3, GapReason.QueueFull));
        await rig.TakeAsync(1);
        await rig.PassAsync(() => rig.Queue.Miss(1, GapReason.QueueFull));
        await rig.TakeAsync(1);
        var early = rig.Follow.Rig.Lost.Count;
        await rig.EndBySensorsAsync();
        await rig.Follow.Rig.UntilAsync(() => !rig.Follow.Rig.Lost.IsEmpty, "The word about lost photos");

        Assert.Multiple(() =>
        {
            Assert.That(early, Is.Zero);
            Assert.That(rig.Follow.Rig.Lost.Select(loss => (loss.Cause, loss.Photos)),
                Is.EqualTo(new[] { (LossCause.EyeFull, 4L) }));
            Assert.That(rig.Follow.Rig.Passed.Losses.Count,
                Is.EqualTo(new PhotoCount(9, 4, LossCause.EyeFull, false)));
        });
    }

    /// <summary>A camera that gives nothing at all while somebody moves is told of, with how many it owed.</summary>
    [Test]
    public async Task ACameraThatGivesNothing_IsToldOf()
    {
        await using var rig = new StreamRig();
        rig.Follow.Show(FollowRig.Nobody);
        await rig.MoveAsync();
        await rig.PassAsync(() => rig.Queue.Miss(5, GapReason.CameraFailed));
        rig.Queue.Says = StreamTrouble.TooWarm;
        await rig.PassUntilOverAsync();
        await rig.Follow.Rig.UntilAsync(() => !rig.Follow.Rig.Lost.IsEmpty, "The word about lost photos");

        Assert.That(rig.Follow.Rig.Lost.Select(loss => (loss.Cause, loss.Photos)),
            Is.EqualTo(new[] { (LossCause.Camera, 5L) }));
    }

    /// <summary>
    /// The camera opens once more within one movement, and may first rest after its last closing. The Eye chose that
    /// rest itself, so what was due meanwhile is neither told, nor counted as lost, nor as taken. The five
    /// taken are the look's photo and these four.
    /// </summary>
    [TestCase(GapReason.CameraOpening)]
    [TestCase(GapReason.CameraClosed)]
    public async Task ACameraThatOpensAgainWithinAMovement_LostNothing(GapReason before)
    {
        await using var rig = new StreamRig();
        rig.Follow.ShowInTurn(Nobody, Sits, Sits);
        await rig.MoveAsync();
        await rig.PassAsync(() => rig.Queue.Miss(2, GapReason.CameraOpening));
        await rig.TakeAsync(2);
        await rig.PassAsync(() => rig.Queue.Miss(10, before));
        await rig.PassAsync(() => rig.Queue.Miss(4, GapReason.CameraOpening));
        await rig.TakeAsync(2);
        await rig.EndBySensorsAsync();
        await rig.UntilEndsAsync(1);

        Assert.That(rig.Follow.Rig.Lost, Is.Empty);
        Assert.That(rig.Follow.Rig.Passed.Losses.Count, Is.EqualTo(new PhotoCount(5, 0, null, false)));
    }

    /// <summary>
    /// The camera stays closed for far longer than it ever rests, with somebody there. That is a silence nobody chose,
    /// so all of it is told and counted, and what comes after it too.
    /// </summary>
    [Test]
    public async Task ACameraThatStaysClosedTooLong_IsToldOf()
    {
        await using var rig = new StreamRig();
        rig.Follow.ShowInTurn(Nobody, Sits, Sits);
        await rig.MoveAsync();
        await rig.TakeAsync(2);
        await rig.PassAsync(() => rig.Queue.Miss(15, GapReason.CameraClosed));
        await rig.PassAsync(() => rig.Queue.Miss(15, GapReason.CameraClosed));
        await rig.PassAsync(() => rig.Queue.Miss(1, GapReason.CameraClosed));
        await rig.EndBySensorsAsync();
        await rig.Follow.Rig.UntilAsync(() => !rig.Follow.Rig.Lost.IsEmpty, "The word about lost photos");

        Assert.That(rig.Follow.Rig.Lost.Select(loss => (loss.Cause, loss.Photos)),
            Is.EqualTo(new[] { (LossCause.Camera, 31L) }));
    }

    /// <summary>
    /// The photos break off for another reason while the camera still opens or rests. No photo was lost by that.
    /// </summary>
    [TestCase(GapReason.CameraOpening)]
    [TestCase(GapReason.CameraClosed)]
    public async Task BrokenOffWhileItOpensOrRests_NothingIsLost(GapReason why)
    {
        await using var rig = new StreamRig();
        rig.Follow.Show(FollowRig.Nobody);
        await rig.MoveAsync();
        await rig.PassAsync(() => rig.Queue.Miss(3, why));
        rig.Queue.Says = StreamTrouble.TooWarm;
        await rig.PassUntilOverAsync();

        Assert.That(rig.Follow.Rig.Passed.Losses.Count.Lost, Is.Zero);
    }

    /// <summary>
    /// A camera that fails to open is a fault, so what was told as its opening before that is lost too. A photo that
    /// came in between shows that the opening before it was one.
    /// </summary>
    [Test]
    public async Task AnOpeningThatFails_IsToldWithAllItOwed()
    {
        await using var rig = new StreamRig();
        rig.Follow.ShowInTurn(Nobody, Sits, Sits);
        await rig.MoveAsync();
        await rig.PassAsync(() => rig.Queue.Miss(7, GapReason.CameraOpening));
        await rig.TakeAsync(2);
        await rig.PassAsync(() => rig.Queue.Miss(3, GapReason.CameraOpening));
        await rig.PassAsync(() => rig.Queue.Miss(1, GapReason.CameraFailed));
        await rig.EndBySensorsAsync();
        await rig.Follow.Rig.UntilAsync(() => !rig.Follow.Rig.Lost.IsEmpty, "The word about lost photos");

        Assert.That(rig.Follow.Rig.Lost.Select(loss => (loss.Cause, loss.Photos)),
            Is.EqualTo(new[] { (LossCause.Camera, 4L) }));
    }

    /// <summary>Has a disk that takes everything note what it gets.</summary>
    internal static NotedPhotos KeepIn(StreamRig rig)
    {
        var disk = new NotedPhotos();
        rig.Follow.Rig.Passed.Keeper = disk;
        return disk;
    }

    /// <summary>What the reader says of a look's photo.</summary>
    private static Task<string> Nobody() => Task.FromResult(FollowRig.Nobody);

    /// <summary>What the reader says of a packet.</summary>
    private static Task<string> Sits() => Task.FromResult(PacketBurstRig.Sits);
}
