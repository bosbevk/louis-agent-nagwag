using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Tests.Photos.Asking;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Beside;

/// <summary>A burst runs beside the watch, which goes on looking after whoever comes meanwhile.</summary>
public sealed class PacketsBesideTests
{
    /// <summary>
    /// Somebody who comes during a burst is looked at and told of while it still runs, in one of its own stills.
    /// </summary>
    [Test]
    public async Task SomebodyNewDuringABurst_IsLookedAtBeforeItEnds()
    {
        await using var rig = new PacketBurstRig(checkpoints: 8);
        rig.Follow.ShowInTurn(() => Task.FromResult(FollowRig.Nobody), () => Task.FromResult(FollowRig.AMan()));
        await BeginABurstAsync(rig);

        rig.Follow.Rig.Move();
        await rig.PassAsync(1);
        await rig.Follow.Rig.UntilToldAsync(1);
        await rig.UntilPausedAsync();

        Assert.Multiple(() =>
        {
            Assert.That(rig.Ends, Is.Empty, "the burst goes on");
            Assert.That(rig.Follow.Steps.Single(), Is.EqualTo("Somebody in a black hoodie is sitting on the left."));
            Assert.That(rig.Follow.Camera.Asks, Is.EqualTo(5), "the first look and the burst's four stills");
        });
    }

    /// <summary>
    /// The still is offered as it lands, so a model that takes its time over the look delays no burst. The end of the
    /// listening then stops the burst at once, and waits for no reading.
    /// </summary>
    [Test]
    public async Task ASlowReading_NeitherDelaysTheBurst_NorItsEnd()
    {
        await using var rig = new PacketBurstRig(checkpoints: 8, freshFor: 1);
        rig.Follow.ShowInTurn();
        rig.Follow.Rig.Watch.Hear(SensorsNow.Notices);
        rig.Follow.Rig.Move();
        await rig.UntilAskedAsync(1);

        await rig.PassAsync(5);
        await rig.UntilPausedAsync();
        // The reading takes longer than a sighting stands, and still the stills have come all along.
        Assert.That((rig.Follow.Camera.Asks, rig.Follow.Reader.Asks.Count), Is.EqualTo((7, 1)));

        rig.Follow.Rig.Watch.HearTheEnd();
        await rig.UntilEndedAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(rig.Ends.Single(), Does.StartWith("ended: the chat or its listening ended"));
    }

    /// <summary>
    /// The stills are over while the last packet waits for the reader, so a look then asks the camera at once.
    /// </summary>
    [Test]
    public async Task WhileTheLastPacketWaits_ALookAsksTheCamera()
    {
        await using var rig = new PacketBurstRig(checkpoints: 8);
        rig.Follow.ShowInTurn(() => Task.FromResult(FollowRig.Nobody));
        await rig.MoveAsync();
        await rig.PassAsync(14);
        await rig.UntilPausedAsync();
        rig.Follow.Rig.Watch.Hear(SensorsNow.Nothing);
        await rig.PassAsync(4);
        await rig.Follow.Camera.UntilAsync(() => rig.Follow.Camera.Asks == 20, "The last packet's still");

        rig.Follow.Rig.Move();
        // Well before the reader's own limit, after which the last packet would have its place anyhow.
        await rig.Follow.Camera.UntilAsync(() => rig.Follow.Camera.Asks == 21, "The look's own ask")
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(rig.Ends, Is.Empty, "the last packet still waits");
    }

    /// <summary>A sensor's line that is held during a burst is shown as soon as the look for it fails.</summary>
    [Test]
    public async Task ALineHeldDuringABurst_IsShownWhileItStillRuns()
    {
        await using var rig = new PacketBurstRig(checkpoints: 8);
        var release = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        rig.Follow.ShowInTurn(() => Task.FromResult(FollowRig.Nobody), () => release.Task);
        await BeginABurstAsync(rig);
        var before = rig.Follow.Rig.Shown.Count;
        rig.Follow.Rig.Move();
        await rig.PassAsync(1);
        await rig.UntilAskedAsync(2);
        var whileHeld = rig.Follow.Rig.Shown.Count;

        release.SetException(new HttpRequestException());
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Rig.Shown.Count > before, "The held line");

        Assert.That((whileHeld, rig.Ends.Count), Is.EqualTo((before, 0)));
    }

    /// <summary>When the camera refuses the burst's next still, a look that waited for it asks itself.</summary>
    [Test]
    public async Task ABurstThatEndsUnderALook_LeavesItTheCamera()
    {
        await using var rig = new PacketBurstRig(checkpoints: 8);
        rig.Follow.ShowInTurn(() => Task.FromResult(FollowRig.Nobody), () => Task.FromResult(FollowRig.AMan()));
        await BeginABurstAsync(rig);

        rig.Follow.Camera.Refusals.Enqueue(StagedCamera.RefusalWith(ToolRefusal.StateChanged));
        rig.Follow.Rig.Move();
        await rig.PassAsync(1);
        await rig.Follow.Rig.UntilToldAsync(1);
        // The look goes on as soon as the stills are over, which is before the burst writes its line.
        await rig.UntilEndedAsync();

        Assert.That(rig.Ends.Single(), Does.StartWith("ended: the camera gave no still"));
        // A look, three stills, a refused one and the look's own, which a new burst may already follow.
        Assert.That(rig.Follow.Camera.Asks, Is.GreaterThanOrEqualTo(6));
    }

    /// <summary>
    /// The watch's own look finds another Eye, which ends the watch and the burst beside it with no more asks.
    /// </summary>
    [Test]
    public async Task TheWatchEndingByItself_StopsTheBurst()
    {
        await using var rig = new PacketBurstRig(checkpoints: 8);
        await BeginABurstAsync(rig);
        var asks = rig.Follow.Camera.Asks;

        rig.Follow.Rig.Health = EventPhotosRig.HealthWith([]);
        rig.Follow.Rig.MoveWithNoNewEvent();
        await rig.UntilEndedAsync();
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Rig.Watch.Condition == WatchCondition.Off, "The end");
        rig.Follow.Rig.Clock.Advance(TimeSpan.FromSeconds(3));
        await Task.Delay(TimeSpan.FromMilliseconds(50));

        Assert.That(rig.Ends.Single(), Does.StartWith("ended: the chat or its listening ended"));
        Assert.That(rig.Follow.Camera.Asks, Is.EqualTo(asks));
    }

    /// <summary>A watch that nobody handed a detector, or whose photos have a pace, has nothing beside it.</summary>
    [TestCase(false, 0)]
    [TestCase(true, 5)]
    public async Task AWatchThatTakesNoBursts_StartsNoRunner(bool hasDetector, int photoEvery)
    {
        await using var rig = new PacketBurstRig();
        var limits = rig.Follow.Rig.Limits with { PhotoEvery = TimeSpan.FromSeconds(photoEvery) };
        using var chat = new CancellationTokenSource();

        var packets = rig.MakePackets(limits, hasDetector, new Quietness(), chat.Token);

        // One that runs ends only with the chat, so one that is over already was never there.
        Assert.That(packets.Ended.IsCompleted, Is.True);
    }

    /// <summary>Has a burst run whose third still is in and whose next one waits for its time.</summary>
    private static async Task BeginABurstAsync(PacketBurstRig rig)
    {
        await rig.MoveAsync();
        await rig.PassAsync(2);
        await rig.UntilPausedAsync();
    }
}
