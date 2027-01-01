using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Reading.Turns;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed.Slow;

/// <summary>
/// While a slow model reads a set of photos, an ordinary look at a photo of the same seconds waits. The look is due
/// five seconds after the first one, and the set is there a second before that.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class LooksThatWaitTests
{
    private readonly TaskCompletionSource<string> _set =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private PretendSpotter _finder = null!;

    /// <summary>It comes as soon as the model has read the set.</summary>
    [Test]
    public async Task OnceTheSetIsRead_TheLookComes()
    {
        await using var rig = Open();
        await rig.MoveAsync();
        await rig.TakeAsync(11);
        await StaysAtOneLookAsync(rig);

        _set.SetResult(PacketBurstRig.Sits);
        await UntilTheSecondLookAsync(rig);
    }

    /// <summary>Somebody new never waits for a set.</summary>
    [Test]
    public async Task WithSomebodyNew_TheLookComesAtOnce()
    {
        await using var rig = Open();
        await rig.MoveAsync();
        await rig.TakeAsync(11);
        await StaysAtOneLookAsync(rig);

        _finder.Boxes = [JudgeRig.Person];
        await rig.TakeAsync(2);
        await UntilTheSecondLookAsync(rig);
    }

    /// <summary>A model that is stuck in a set holds no look up for longer than five seconds.</summary>
    [Test]
    public async Task WithASetThatTakesLong_TheLookComesAfterFiveSeconds()
    {
        await using var rig = Open();
        await rig.MoveAsync();
        await rig.TakeAsync(11);
        // It is due by now, and its five seconds begin here.
        await StaysAtOneLookAsync(rig);
        await rig.TakeAsync(6);
        await StaysAtOneLookAsync(rig);

        await rig.TakeAsync(6);
        await UntilTheSecondLookAsync(rig);
    }

    /// <summary>A fast model reads both side by side, so no look waits.</summary>
    [Test]
    public async Task WithAFastModel_NoLookWaits()
    {
        await using var rig = Open(isSlow: false);
        await rig.MoveAsync();
        await rig.TakeAsync(11);

        await UntilTheSecondLookAsync(rig);
    }

    /// <summary>A watch whose model doesn't answer about a set until the test has it.</summary>
    private StreamRig Open(bool isSlow = true)
    {
        var rig = new StreamRig(judge: awake =>
        {
            _finder = new PretendSpotter(awake.Clock);
            var book = new StillBook(_finder, new LocalTracker(new TrackLimits(), awake.Clock));
            return new PhotoJudge(book, SpotLimits.Default, new AwakeLog(awake.Log), awake.Clock);
        }, readsAll: isSlow, asksHands: false,
            change: limits => limits with { NextLookAfter = TimeSpan.FromSeconds(5) });
        rig.Follow.ShowInTurn([.. Enumerable.Repeat(AnswerAsync, 50)]);
        return rig;
    }

    private Task<string> AnswerAsync() =>
        FirstInLine.Look is null ? _set.Task : Task.FromResult(FollowRig.Nobody);

    private static int CountLooks(StreamRig rig) => rig.Follow.Reader.Asks.Count(ask => ask.IsACount);

    /// <summary>A look that didn't wait would have begun within this short while.</summary>
    private static async Task StaysAtOneLookAsync(StreamRig rig)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(200));
        Assert.That(CountLooks(rig), Is.EqualTo(1));
    }

    private static Task UntilTheSecondLookAsync(StreamRig rig) =>
        rig.Follow.Rig.UntilAsync(() => CountLooks(rig) >= 2, "The second look");
}
