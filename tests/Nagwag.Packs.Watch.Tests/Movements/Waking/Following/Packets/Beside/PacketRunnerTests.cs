using System.Collections.Concurrent;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Tests.Photos.Asking;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Beside;

/// <summary>Runs the bursts beside the watch: one at a time, whatever becomes of one, until the chat ends.</summary>
public sealed class PacketRunnerTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    /// <summary>A burst that breaks is written down and costs itself alone, so the next still begins another.</summary>
    [Test]
    public async Task AFaultInOneBurst_LeavesTheNextOneItsTurn()
    {
        await using var follow = new FollowRig();
        using var chat = new CancellationTokenSource();
        var runs = 0;
        var runner = Make(follow, chat.Token, (_, _) => Interlocked.Increment(ref runs) == 1
            ? throw new InvalidOperationException("a street, a face")
            : Task.FromResult(false));

        runner.Offer(Offer(1));
        await follow.Rig.UntilAsync(() => runs == 1 && follow.Story.Pace.Burst is null, "The first burst's end");
        runner.Offer(Offer(2));
        await follow.Rig.UntilAsync(() => runs == 2 && follow.Story.Pace.Burst is null, "The second burst");
        await chat.CancelAsync();
        await runner.Ended.WaitAsync(Patience);

        var line = follow.Rig.Log.Lines.Single().Text;
        Assert.That(line, Does.Contain("InvalidOperationException").And.Not.Contain("street"));
    }

    /// <summary>
    /// A burst that was called off gives its place to the next still at once, and its end leaves that one alone: looks
    /// still find its stills. A third still, offered while one runs, begins none.
    /// </summary>
    [Test]
    public async Task ABurstCalledOff_EndsWithoutTakingThePlaceOfTheNext()
    {
        await using var follow = new FollowRig();
        using var chat = new CancellationTokenSource();
        TaskCompletionSource<bool>[] ends = [NewEnd(), NewEnd(), NewEnd()];
        var ran = new ConcurrentQueue<long>();
        var runner = Make(follow, chat.Token, (offer, _) =>
        {
            ran.Enqueue(offer.First.CaptureSequence);
            return ends[ran.Count - 1].Task;
        });
        var (first, second) = (Offer(1), Offer(2));
        runner.Offer(first);
        await follow.Rig.UntilAsync(() => ran.Count == 1, "The first burst");
        first.Stills.Stop(PacketEnd.AnotherVisit);
        runner.Offer(second);

        ends[0].SetResult(false);
        await follow.Rig.UntilAsync(() => ran.Count == 2, "The second burst");
        var found = follow.Story.Pace.Burst;
        runner.Offer(Offer(3));
        ends[1].SetResult(false);
        ends[2].SetResult(false);
        await follow.Rig.UntilAsync(() => follow.Story.Pace.Burst is null, "The end of all bursts");
        await chat.CancelAsync();
        await runner.Ended.WaitAsync(Patience);

        Assert.That(found, Is.SameAs(second.Stills));
        Assert.That(ran, Is.EqualTo(new long[] { 1, 2 }));

        /// <summary>What a burst waits for until the test ends it.</summary>
        static TaskCompletionSource<bool> NewEnd() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>What a turn sets for the work it starts never reaches a burst whose still was left in it.</summary>
    [Test]
    public async Task ABurst_CarriesNothingOfTheTurnThatLeftItsStill()
    {
        await using var follow = new FollowRig();
        using var chat = new CancellationTokenSource();
        var turn = new AsyncLocal<string?>();
        var seen = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var runner = Make(follow, chat.Token, (_, _) =>
        {
            seen.SetResult(turn.Value);
            return Task.FromResult(false);
        });

        turn.Value = "a turn";
        runner.Offer(Offer(1));

        Assert.That(await seen.Task.WaitAsync(Patience), Is.Null);
        await chat.CancelAsync();
    }

    /// <summary>One beside this watch, whose bursts do this.</summary>
    private static PacketRunner Make(FollowRig follow, CancellationToken ending,
        Func<PacketOffer, CancellationToken, Task<bool>> run) =>
        new((offer, stop) => BurstRun.Whole(run(offer, stop)), follow.Story.Pace, new AwakeLog(follow.Rig.Log), ending);

    /// <summary>The still with this number, of a look a moment ago.</summary>
    private static PacketOffer Offer(long sequence)
    {
        var first = new EyePhoto(StagedCamera.Picture, "") { CaptureSequence = sequence };
        return new PacketOffer(first, new BurstStills(first, TimeProvider.System), EventPhotosRig.Began, EventAt: 0,
            () => false, () => SensorsNow.Notices, CancellationToken.None, QuietChanges: 0);
    }
}
