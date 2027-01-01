using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Tests.Photos.Asking;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets;

/// <summary>What ends a burst, what becomes then of a packet being read, and what the log keeps of it.</summary>
public sealed class PacketEndingTests
{
    /// <summary>
    /// When only the stills end, the packet at the reader and the one that waits are both still read.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task TheStillsEnding_LetsTheAcceptedPacketsBeRead(bool refused)
    {
        // More than its time has room for, so a still that is due as the time runs out never makes it the last one.
        await using var rig = new PacketBurstRig(checkpoints: 40);
        var release = HoldPackets(rig);
        await rig.MoveAsync();
        await rig.PassAsync(6);
        await rig.UntilAskedAsync(2);
        await rig.PassAsync(6);
        await rig.UntilPausedAsync();
        await EndTheStillsAsync(rig, refused);
        var wasCancelled = rig.NewestAsk.IsCancellationRequested;

        release.SetResult(PacketBurstRig.Sits);
        await rig.UntilBackAsync();

        Assert.Multiple(() =>
        {
            Assert.That(wasCancelled, Is.False);
            Assert.That(rig.Packets, Has.Count.EqualTo(2));
            Assert.That(rig.Ends.Single(), Does.StartWith(refused ? "ended: the camera" : "ended: its time was up")
                .And.Contain("packets read: 2, failed: 0"));
        });
    }

    /// <summary>What a packet shows counts for the visit its burst began in, though that may be over by then.</summary>
    [Test]
    public async Task APacketReadInTheNextVisit_CountsForItsOwn()
    {
        PhotoJudge judge = null!;
        await using var rig = new PacketBurstRig(checkpoints: 40, judge: made =>
        {
            var finder = new PretendSpotter(made.Clock) { Boxes = [JudgeRig.Person] };
            var book = new StillBook(finder, new LocalTracker(new TrackLimits(), made.Clock));
            return judge = new PhotoJudge(book, SpotLimits.Default, new AwakeLog(made.Log), made.Clock);
        });
        var release = HoldPackets(rig);
        rig.Follow.ShowCount(0);
        await rig.MoveAsync();
        var before = judge.Visit;
        await rig.PassAsync(6);
        await rig.UntilAskedAsync(3);

        judge.BeginVisit();
        await rig.PassAsync(6);
        await rig.UntilPausedAsync();
        await EndTheStillsAsync(rig, refused: true);
        release.SetResult(PacketBurstRig.Sits);
        await rig.UntilBackAsync();

        Assert.That((before.Maybes.IsAny, judge.Maybes.IsAny), Is.EqualTo((true, false)));
    }

    /// <summary>A reader that never answers holds the watch for no longer than its bound.</summary>
    [Test]
    public async Task AReadThatHangsAfterTheStills_IsLetGoAtItsBound()
    {
        await using var rig = new PacketBurstRig(checkpoints: 8);
        HoldPackets(rig);
        await rig.MoveAsync();
        await rig.PassAsync(6);
        await rig.UntilAskedAsync(2);
        await EndTheStillsAsync(rig, refused: true);

        var bound = TimeSpan.FromSeconds(30);
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Rig.Clock.Runs(bound), "The bound on the reads");
        rig.Follow.Rig.Clock.Advance(bound);
        await rig.UntilBackAsync();

        Assert.Multiple(() =>
        {
            Assert.That(rig.NewestAsk.IsCancellationRequested, Is.True);
            Assert.That(rig.Ends.Single(), Does.Contain("packets read: 0, failed: 1"));
        });
    }

    /// <summary>
    /// Quiet, the end of the listening, another Eye, the end of the chat, a new visit and a provider with no credit
    /// each cancel the paid read at once, and no still or read follows.
    /// </summary>
    [TestCase("quiet", "quiet was asked for")]
    [TestCase("end", "the chat or its listening ended")]
    [TestCase("another eye", "the chat or its listening ended")]
    [TestCase("another eye at the camera", "another Eye answers")]
    [TestCase("chat", "the chat or its listening ended")]
    [TestCase("another visit", "another visit began")]
    [TestCase("no credit", "there was no credit")]
    public async Task WhateverStopsTheLooking_CancelsAPaidReadAtOnce(string by, string why)
    {
        await using var rig = new PacketBurstRig(checkpoints: 8);
        HoldPackets(rig);
        await rig.MoveAsync();
        await rig.PassAsync(6);
        await rig.UntilAskedAsync(2);
        await rig.Follow.Camera.UntilAsync(() => rig.Follow.Camera.Asks == 8, "The checkpoint's still");
        await StopAsync();
        await rig.Follow.Rig.UntilAsync(() => rig.NewestAsk.IsCancellationRequested, "The read's stop");
        await rig.UntilEndedAsync();
        rig.Follow.Rig.Clock.Advance(TimeSpan.FromSeconds(3));

        // A still that wrongly follows is asked for within this.
        await Task.Delay(TimeSpan.FromMilliseconds(50));

        Assert.That((rig.Follow.Camera.Asks, rig.Follow.Reader.Asks.Count), Is.EqualTo((8, 2)));
        Assert.That(rig.Ends.Single(), Does.StartWith($"ended: {why}"));

        /// <summary>Stops the looking in one of its ways.</summary>
        async Task StopAsync()
        {
            var watch = rig.Follow.Rig.Watch;
            switch (by)
            {
                case "quiet":
                    watch.SetQuiet(true);
                    break;
                case "end":
                    watch.HearTheEnd();
                    break;
                case "another eye":
                    watch.HearAnotherEye();
                    break;
                case "chat":
                    await watch.DisposeAsync();
                    break;
                case "another visit":
                    rig.Follow.Story.BeginVisit();
                    break;
                case "no credit":
                    rig.Follow.Story.Pace.Rest();
                    break;
                default:
                    rig.Follow.Rig.Health = EventPhotosRig.HealthWith([DevicePart.CameraModule]);
                    await rig.PassAsync(1);
                    break;
            }
        }
    }

    /// <summary>
    /// Sensors that die down, if only for a moment, end the burst after the packet it is at, with six stills before the
    /// full one. One line then says how it went, in counts and fixed words alone.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task SensorsThatDieDown_EndTheBurst_WhichLeavesOneLine(bool forAMoment)
    {
        await using var rig = new PacketBurstRig(checkpoints: 8);
        rig.Follow.ShowInTurn(() => Task.FromResult(FollowRig.Nobody), () => Task.FromResult(PacketBurstRig.Sits));
        await rig.MoveAsync();
        await rig.PassAsync(2);
        await rig.UntilPausedAsync();
        rig.Follow.Rig.Watch.Hear(SensorsNow.Nothing);
        if (forAMoment) rig.Follow.Rig.Watch.Hear(SensorsNow.Notices);
        await rig.PassAsync(4);
        await rig.UntilEndedAsync();

        var line = rig.Ends.Single();
        Assert.Multiple(() =>
        {
            Assert.That(line, Does.StartWith("ended: nobody was in view any more, or the sensors were quiet. " +
                "Stills taken: 7. Of its packets read: 1, failed: 0, dropped: 0, missed: 0."));
            Assert.That(line, Does.EndWith("of them by a failure: 0.").And.Not.Contain("sits"));
            Assert.That(rig.Packets.Single().Action!.Prior, Has.Count.EqualTo(6));
            Assert.That(rig.Follow.Rig.TurnsCounted, Is.EqualTo(2), "the packet's cost is counted too");
        });
    }

    /// <summary>
    /// The reader answers the ordinary look, and holds two packets and one more look until the test lets them go.
    /// </summary>
    private static TaskCompletionSource<string> HoldPackets(PacketBurstRig rig)
    {
        var release = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        rig.Follow.ShowInTurn(() => Task.FromResult(FollowRig.Nobody), Hold, Hold, Hold);
        return release;

        /// <summary>An answer that comes once the test says so.</summary>
        Task<string> Hold() => release.Task;
    }

    /// <summary>Has the camera refuse the next still, or the burst's time run out.</summary>
    private static async Task EndTheStillsAsync(PacketBurstRig rig, bool refused)
    {
        if (refused)
        {
            var asks = rig.Follow.Camera.Asks;
            rig.Follow.Camera.Refusals.Enqueue(StagedCamera.RefusalWith(ToolRefusal.StateChanged));
            await rig.PassAsync(1);
            await rig.Follow.Camera.UntilAsync(() => rig.Follow.Camera.Asks > asks, "The refused still");
        }
        else
        {
            rig.Follow.Rig.Clock.Advance(rig.Follow.Rig.Limits.TurnTime);
        }

        // A read that is wrongly cut off is cut off within this.
        await Task.Delay(TimeSpan.FromMilliseconds(100));
    }
}
