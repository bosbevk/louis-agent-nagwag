using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed;

/// <summary>
/// What waited while a model was thinking is read afterwards, and never before anything newer. Photos are told apart by
/// the number each has in the chat.
/// </summary>
public sealed class CatchUpTests
{
    /// <summary>The newest packet always goes first, one that comes in between too, and then the older ones.</summary>
    [Test]
    public async Task WhatWaited_IsReadAfterwards_TheNewestFirst()
    {
        await using var rig = new StreamRig();
        var (first, second) = (Hold(), Hold());
        rig.Follow.ShowInTurn(Nobody, () => first.Task, () => second.Task, Sits, Sits, Sits);
        await rig.MoveAsync();
        await rig.TakeAsync(7);
        await rig.UntilAskedAsync(2);
        await rig.TakeAsync(18);
        first.SetResult(PacketBurstRig.Sits);
        await rig.UntilAskedAsync(3);
        await rig.TakeAsync(6);
        second.SetResult(PacketBurstRig.Sits);
        await rig.UntilReadAsync(5);

        Assert.Multiple(() =>
        {
            Assert.That(Newest(rig), Is.EqualTo(new[] { 7, 25, 31, 19, 13 }));
            Assert.That(rig.Packets.Select(packet => packet.Action!.Prior.Count), Is.All.EqualTo(6));
        });
    }

    /// <summary>
    /// Once the photos are over only the newest packet is still read. The older ones say nothing of now, so they are
    /// counted and let go. A model on the person's own computer reads them all, the newest first.
    /// </summary>
    [TestCase(false, new[] { 7, 25 }, 2)]
    [TestCase(true, new[] { 7, 25, 19, 13 }, 0)]
    public async Task AfterTheLastPhoto_TheNewestIsReadFirst(bool readsAll, int[] read, int dropped)
    {
        await using var rig = new StreamRig(readsAll: readsAll);
        var first = Hold();
        rig.Follow.ShowInTurn(Nobody, () => first.Task, Sits, Sits, Sits);
        await rig.MoveAsync();
        await rig.TakeAsync(7);
        await rig.UntilAskedAsync(2);
        await rig.TakeAsync(18);
        await rig.EndBySensorsAsync();
        first.SetResult(PacketBurstRig.Sits);
        await rig.UntilEndsAsync(1);

        Assert.That(Newest(rig), Is.EqualTo(read));
        Assert.That(rig.Ends.Single(), Does.Contain($"dropped: {dropped}"));
    }

    /// <summary>A new movement's packets go before what is left of the one before it.</summary>
    [Test]
    public async Task ANewMovement_GoesBeforeWhatIsLeftOfTheLast()
    {
        await using var rig = new StreamRig();
        var first = Hold();
        rig.Follow.ShowInTurn(Nobody, () => first.Task, Nobody, Sits, Sits);
        await rig.MoveAsync();
        await rig.TakeAsync(7);
        await rig.UntilAskedAsync(2);
        await rig.TakeAsync(6);
        await rig.EndBySensorsAsync();
        rig.Follow.Rig.Watch.Hear(SensorsNow.Notices);
        rig.Follow.Rig.MoveAfterSeconds(3);
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Story.Pace.Burst is not null, "The next stream");
        await rig.TakeAsync(7);
        await rig.UntilAskedAsync(3);
        // Its packet is in line for the reader only a moment after its last photo.
        await Task.Delay(TimeSpan.FromMilliseconds(50));
        first.SetResult(PacketBurstRig.Sits);
        await rig.UntilReadAsync(3);

        Assert.That(Newest(rig), Is.EqualTo(new[] { 7, 20, 13 }));
    }

    /// <summary>Quiet and the end of the listening let go of what waits, and nothing of it is read later.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AfterAStop_NothingThatWaitedIsRead(bool isQuiet)
    {
        await using var rig = new StreamRig();
        rig.Follow.ShowInTurn(Nobody, () => Hold().Task, Sits, Sits);
        await rig.MoveAsync();
        await rig.TakeAsync(7);
        await rig.UntilAskedAsync(2);
        await rig.TakeAsync(12);
        if (isQuiet) rig.Follow.Rig.Watch.SetQuiet(true);
        else rig.Follow.Rig.Watch.HearTheEnd();
        await rig.UntilEndsAsync(1);
        if (isQuiet) rig.Follow.Rig.Watch.SetQuiet(false);
        // A read that wrongly follows comes within this.
        await Task.Delay(TimeSpan.FromMilliseconds(50));

        Assert.That(rig.Packets, Is.Empty);
        Assert.That(rig.Ends.Single(), Does.Contain("dropped: 2"));
    }

    /// <summary>What couldn't be read within a few minutes of the last photo is let go, and counted.</summary>
    [Test]
    public async Task WhatWaitedTooLong_IsLetGo()
    {
        await using var rig = new StreamRig();
        rig.Follow.ShowInTurn(Nobody, () => Hold().Task);
        await rig.MoveAsync();
        await rig.TakeAsync(7);
        await rig.UntilAskedAsync(2);
        await rig.TakeAsync(6);
        await rig.EndBySensorsAsync();
        rig.Follow.Rig.Clock.Advance(TimeSpan.FromMinutes(1));
        var early = rig.Ends.Count;
        rig.Follow.Rig.Clock.Advance(TimeSpan.FromMinutes(2));
        await rig.UntilEndsAsync(1);

        Assert.That(early, Is.Zero);
        Assert.That(rig.Ends.Single(), Does.Contain("dropped: 1"));
    }

    /// <summary>The number of the newest photo of each packet, in the order the packets were read.</summary>
    private static IEnumerable<long> Newest(StreamRig rig) =>
        rig.Packets.Select(packet => packet.Photo.CaptureSequence);

    /// <summary>An answer that comes when the test says so.</summary>
    private static TaskCompletionSource<string> Hold() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>What the reader says of a look's photo.</summary>
    private static Task<string> Nobody() => Task.FromResult(FollowRig.Nobody);

    /// <summary>What the reader says of a packet.</summary>
    private static Task<string> Sits() => Task.FromResult(PacketBurstRig.Sits);
}
