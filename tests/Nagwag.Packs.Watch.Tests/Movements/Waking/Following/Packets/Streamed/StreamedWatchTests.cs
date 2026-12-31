using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos.Streaming;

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
    /// While a model thinks for twenty seconds the photos go on coming. It gets one packet of all that time after it,
    /// never a row of them, and the log says how many photos were left out and which the Eye didn't have.
    /// </summary>
    [Test]
    public async Task WhileAModelThinks_ThePhotosGoOn_AndOnePacketWaits()
    {
        await using var rig = new StreamRig();
        var release = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        rig.Follow.ShowInTurn(Nobody, () => release.Task, Sits, Sits);
        await rig.MoveAsync();
        await rig.TakeAsync(7);
        await rig.UntilAskedAsync(2);
        await rig.TakeAsync(36);
        await rig.PassAsync(() => rig.Queue.Miss(2, GapReason.Heat));
        var asked = rig.Follow.Reader.Asks.Count;
        release.SetResult(PacketBurstRig.Sits);
        await rig.UntilReadAsync(2);
        await EndBySensorsAsync(rig);

        Assert.Multiple(() =>
        {
            Assert.That(asked, Is.EqualTo(2));
            Assert.That(rig.Packets, Has.Count.EqualTo(2));
            Assert.That(rig.Ends.Single(), Does.Contain("Stills taken: 43.").And.Contain("packets read: 2, failed: 0"));
            Assert.That(rig.Lines.Single(line => line.Contains("heat")), Does.Contain("2").And.Contain("30"));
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
                await PassUntilOverAsync(rig);
                break;
        }

        await rig.UntilOverAsync();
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

        Assert.That((rig.Follow.Rig.Singles.Single(), rig.Queue.Asks, rig.Follow.Camera.Asks), Is.EqualTo((why, 1, 2)));
    }

    /// <summary>What the reader says of the first look's photo.</summary>
    private static Task<string> Nobody() => Task.FromResult(FollowRig.Nobody);

    /// <summary>What the reader says of a packet.</summary>
    private static Task<string> Sits() => Task.FromResult(PacketBurstRig.Sits);

    /// <summary>The sensors go quiet, and stay so until the stream is over.</summary>
    private static async Task EndBySensorsAsync(StreamRig rig)
    {
        rig.Follow.Rig.Watch.Hear(SensorsNow.Nothing);
        await PassUntilOverAsync(rig);
    }

    /// <summary>Lets half seconds pass until the stream is over.</summary>
    private static async Task PassUntilOverAsync(StreamRig rig)
    {
        var tries = 0;
        while (rig.Follow.Story.Pace.Burst is not null && tries++ < 400)
        {
            rig.Follow.Rig.Clock.Advance(TimeSpan.FromMilliseconds(100));
            await Task.Delay(TimeSpan.FromMilliseconds(5));
        }

        await rig.UntilOverAsync();
    }
}
