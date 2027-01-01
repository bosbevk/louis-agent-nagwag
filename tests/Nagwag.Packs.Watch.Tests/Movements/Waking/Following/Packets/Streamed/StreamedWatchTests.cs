using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Movements.Waking.Following.Packets.Streamed;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed;

/// <summary>
/// The watch with a photo every half second: it never stops taking them in while a model thinks, and it stops at once
/// when nobody may look any more.
/// </summary>
public sealed class StreamedWatchTests
{
    /// <summary>Every three seconds of photos are read, and only the first look asks the camera itself.</summary>
    [Test]
    public async Task EachThreeSeconds_AreRead()
    {
        await using var rig = new StreamRig();
        rig.Follow.ShowInTurn(Nobody, Sits, Sits);
        await rig.MoveAsync();
        await rig.TakeAsync(7);
        await rig.UntilReadAsync(1);
        await rig.TakeAsync(6);
        await rig.UntilReadAsync(2);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Packets.Select(packet => packet.Action!.Prior.Count), Is.EqualTo(new[] { 6, 6 }));
            Assert.That(rig.Follow.Camera.Asks, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// While a model thinks for twenty seconds the photos go on coming. Afterwards it gets all of them, and the log
    /// says how many it got and which the Eye didn't have.
    /// </summary>
    [Test]
    public async Task WhileAModelThinks_ThePhotosGoOn_AndAreReadAfterwards()
    {
        await using var rig = new StreamRig();
        var release = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        rig.Follow.ShowInTurn(Nobody, () => release.Task, Sits, Sits, Sits, Sits, Sits, Sits);
        await rig.MoveAsync();
        await rig.TakeAsync(7);
        await rig.UntilAskedAsync(2);
        await rig.TakeAsync(36);
        await rig.PassAsync(() => rig.Queue.Miss(2, GapReason.Heat));
        var asked = rig.Follow.Reader.Asks.Count;
        release.SetResult(PacketBurstRig.Sits);
        await rig.UntilReadAsync(7);
        await EndBySensorsAsync(rig);
        await rig.Follow.Rig.UntilAsync(() => rig.Lines.Any(line => line.Contains("heat")), "The missing ones' line");

        Assert.Multiple(() =>
        {
            Assert.That(asked, Is.EqualTo(2));
            Assert.That(rig.Ends.Single(), Does.Contain("Stills taken: 43.").And
                .Contain("packets read: 7, failed: 0, dropped: 0"));
            Assert.That(rig.Lines.Single(line => line.Contains("heat")), Does.Contain("no photo at 2 places"));
        });
    }

    /// <summary>
    /// Quiet, the end of the listening, the end of the chat and another Eye each cancel the paid read at once, and the
    /// Eye is asked for nothing more.
    /// </summary>
    [TestCase("quiet")]
    [TestCase("end")]
    [TestCase("chat")]
    [TestCase("another eye")]
    [TestCase("another eye at the camera")]
    public async Task WhateverStopsTheLooking_StopsTheStreamAtOnce(string by)
    {
        await using var rig = new StreamRig();
        var never = new TaskCompletionSource<string>();
        rig.Follow.ShowInTurn(Nobody, () => never.Task);
        await rig.MoveAsync();
        await rig.TakeAsync(7);
        await rig.UntilAskedAsync(2);
        var watch = rig.Follow.Rig.Watch;
        switch (by)
        {
            case "quiet":
                watch.SetQuiet(true);
                break;
            case "end":
                watch.HearTheEnd();
                break;
            case "chat":
                await watch.DisposeAsync();
                break;
            case "another eye":
                watch.HearAnotherEye();
                break;
            default:
                // The new Eye's photos are there already, and none of them may come in.
                rig.Follow.Rig.Health = EventPhotosRig.HealthWith([DevicePart.CameraModule]);
                rig.Queue.Restart();
                rig.Queue.Take(3);
                await rig.PassUntilOverAsync();
                break;
        }

        await rig.UntilOverAsync();
        await rig.UntilEndsAsync(1);
        var (asks, reads) = (rig.Queue.Asks, rig.Queue.Reads);
        rig.Queue.Take(3);
        rig.Follow.Rig.Clock.Advance(TimeSpan.FromSeconds(20));
        // An ask that wrongly follows comes within this.
        await Task.Delay(TimeSpan.FromMilliseconds(50));

        Assert.Multiple(() =>
        {
            Assert.That(rig.Follow.Reader.Asks[1].Stop.IsCancellationRequested, Is.True);
            Assert.That((rig.Queue.Asks, rig.Queue.Reads), Is.EqualTo((asks, reads)));
            Assert.That(rig.Ends.Single(), Does.Contain("Stills taken: 7."));
        });
    }

    /// <summary>A packet goes to the model after its wait for a slow finder, unless quiet came meanwhile.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task QuietDuringTheFindersLook_KeepsThePacketFromTheModel(bool isQuiet)
    {
        PretendSpotter finder = null!;
        await using var rig = new StreamRig(judge: awake =>
        {
            finder = new PretendSpotter(awake.Clock);
            var book = new StillBook(finder, new LocalTracker(new TrackLimits(), awake.Clock));
            return new PhotoJudge(book, SpotLimits.Default, new AwakeLog(awake.Log), awake.Clock);
        });
        await rig.MoveAsync();
        finder.TakesToLook = TimeSpan.FromMinutes(5);
        var asks = rig.Follow.Reader.Asks.Count;
        await rig.TakeAsync(6);
        var clock = rig.Follow.Rig.Clock;
        var halfSecond = TimeSpan.FromMilliseconds(500);
        var set = clock.CountSet(halfSecond);
        await rig.TakeAsync(1);
        // The seventh photo sets two waits this long: the next pause of the queue's reader, and the packet's wait for
        // the finder. Time that passes before the second one is set would never end it.
        await rig.Follow.Rig.UntilAsync(() => clock.CountSet(halfSecond) >= set + 2,
            "The packet's wait for the finder");

        rig.Follow.Rig.Watch.SetQuiet(isQuiet);
        // The finder already looks at the first photo, so only the time itself says when the packet has waited enough.
        for (var passed = 0; passed < 30; passed++)
        {
            rig.Follow.Rig.Clock.Advance(TimeSpan.FromMilliseconds(100));
            await Task.Delay(TimeSpan.FromMilliseconds(5));
        }

        if (!isQuiet) await rig.UntilAskedAsync(asks + 1);

        Assert.That(rig.Follow.Reader.Asks.Count, Is.EqualTo(isQuiet ? asks : asks + 1));
    }

    /// <summary>With the setting off, or while it is quiet, the Eye's queue is never even opened.</summary>
    [TestCase(false, false)]
    [TestCase(true, true)]
    public async Task WhenItIsNotWanted_TheEyeHearsNothingOfIt(bool isFast, bool isQuiet)
    {
        await using var rig = new StreamRig(isFast);
        rig.Follow.Show(FollowRig.Nobody);
        if (isQuiet)
        {
            rig.Follow.Rig.Watch.SetQuiet(true);
            rig.Follow.Rig.Watch.Hear(SensorsNow.Notices);
            rig.Follow.Rig.MoveAfterSeconds(3);
        }
        else
        {
            await rig.MoveAsync();
        }

        // A stream that wrongly begins opens a line within this.
        await Task.Delay(TimeSpan.FromMilliseconds(50));

        Assert.That(rig.Queue.Opened, Is.Zero);
    }

    /// <summary>Once the sensors are quiet the photos end, and what came after the last packet is read too.</summary>
    [Test]
    public async Task QuietSensors_EndIt_WithALastPacket()
    {
        await using var rig = new StreamRig();
        rig.Follow.ShowInTurn(Nobody, Sits, Sits);
        await rig.MoveAsync();
        await rig.TakeAsync(10);
        await EndBySensorsAsync(rig);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Packets, Has.Count.EqualTo(2));
            Assert.That(rig.Follow.Rig.Singles, Is.Empty);
        });
    }

    /// <summary>
    /// An Eye that doesn't allow it leaves the watch with its single photos. The person hears why once, and the Eye
    /// isn't asked again at every movement.
    /// </summary>
    [TestCase(StreamTrouble.TooWarm)]
    [TestCase(StreamTrouble.NotOffered)]
    public async Task AnEyeThatSaysNo_LeavesSinglePhotos_AndIsToldOnce(StreamTrouble why)
    {
        await using var rig = new StreamRig();
        rig.Follow.Show(FollowRig.Nobody);
        rig.Queue.Says = why;
        await rig.MoveAsync();
        await rig.Follow.Rig.UntilAsync(() => !rig.Follow.Rig.Singles.IsEmpty, "The word about single photos");
        await rig.UntilOverAsync();
        await rig.Follow.LookAsync();

        // Asked beside the first single photo and once by the stream, and not at all at the second movement.
        Assert.That((rig.Follow.Rig.Singles.Single(), rig.Queue.Asks, rig.Follow.Camera.Asks), Is.EqualTo((why, 2, 2)));
    }

    /// <summary>
    /// An Eye whose program is older than this one is asked once, leaves the watch with its single photos, and the
    /// person hears why once.
    /// </summary>
    [Test]
    public async Task AnOlderEye_LeavesSinglePhotos_AndIsToldOnce()
    {
        await using var rig = new StreamRig();
        rig.Follow.Show(FollowRig.Nobody);
        rig.Queue.IsOlder = true;
        await rig.MoveAsync();
        await rig.Follow.Rig.UntilAsync(() => !rig.Follow.Rig.Singles.IsEmpty, "The word about single photos");
        await rig.UntilOverAsync();
        await rig.Follow.LookAsync();

        Assert.That((rig.Follow.Rig.Singles.Single(), rig.Follow.Camera.Asks), Is.EqualTo((StreamTrouble.OlderEye, 2)));
    }

    /// <summary>
    /// That one sensor's photos of this hour are used up is told each time it happens, though the sensor is quiet
    /// again, and not for each movement in the same hour.
    /// </summary>
    [Test]
    public async Task AnHourThatIsUsedUp_IsToldOnce_AndAgainInALaterHour()
    {
        await using var rig = new AwakeRig();
        var instead = new SinglePhotosInstead(rig.Parts, rig.Clock);

        instead.Begin(StreamTrouble.OneSensorUsedUp, isWanted: false);
        rig.Clock.Advance(TimeSpan.FromMinutes(59));
        instead.Begin(StreamTrouble.OneSensorUsedUp, isWanted: true);
        var inTheHour = rig.Singles.Count;
        rig.Clock.Advance(TimeSpan.FromMinutes(1));
        instead.Begin(StreamTrouble.OneSensorUsedUp, isWanted: true);

        Assert.That((inTheHour, rig.Singles.Count), Is.EqualTo((1, 2)));
    }

    /// <summary>What the reader says of the first look's photo.</summary>
    private static Task<string> Nobody() => Task.FromResult(FollowRig.Nobody);

    /// <summary>What the reader says of a packet.</summary>
    private static Task<string> Sits() => Task.FromResult(PacketBurstRig.Sits);

    /// <summary>The sensors go quiet, and stay so until the stream is over and read.</summary>
    private static async Task EndBySensorsAsync(StreamRig rig)
    {
        await rig.EndBySensorsAsync();
        await rig.UntilEndsAsync(1);
    }
}
