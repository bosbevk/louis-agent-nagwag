using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed.EachLookedAt;

/// <summary>Every photo of a movement goes through the person finder, and the log counts each one it didn't.</summary>
public sealed class EveryPhotoLookedAtTests
{
    private PretendSpotter _finder = null!;

    /// <summary>
    /// The finder takes longer than a photo takes to come, and the movement ends, by the sensors or by quiet. It goes
    /// on until it saw the look's photo and all six of the stream, each once.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ASlowFinder_SeesThemAll_AlsoAfterTheMovement(bool isQuiet)
    {
        await using var rig = await TakeSixAsync(TimeSpan.FromSeconds(0.8));

        if (isQuiet) rig.Follow.Rig.Watch.SetQuiet(true);
        else rig.Follow.Rig.Watch.Hear(SensorsNow.Nothing);
        await PassUntilEndedAsync(rig);

        Assert.That(rig.Ends.Single(), Does.Contain("Stills the detector didn't judge: 0,"));
        Assert.That(rig.Lines, Has.One.Contains("came in: 7, looked at by the person finder: 7, not looked at: 0.")
            .And.Matches(@"waited for it at once: \d+\. Seconds from the last photo until none waited: \d+\.\d\.$"));
        Assert.That(rig.Lines, Has.Exactly(7).Matches(
            @"finder and the photo of .+: waited \d+\.\d\d s, took \d+\.\d\d s, looked at\. Stopped and .+: \d+\.$"));
        // The look's photo has a count of its own in a test, which begins at 1 too.
        Assert.That(_finder.Asked.Order(), Is.EqualTo(new long[] { 1, 1, 2, 3, 4, 5, 6 }));
    }

    /// <summary>When the chat closes first, whatever still waits is counted as not looked at.</summary>
    [Test]
    public async Task WhenTheChatCloses_TheRestCountsAsNotLookedAt()
    {
        await using var rig = await TakeSixAsync(TimeSpan.FromHours(1));

        await rig.Follow.Rig.Watch.DisposeAsync();
        await rig.UntilEndsAsync(1);

        Assert.That(rig.Ends.Single(), Does.Contain("Stills the detector didn't judge: 6,"));
        Assert.That(rig.Lines, Has.One.Contains("looked at by the person finder: 1, not looked at: 6.")
            .And.EndsWith("until none waited: some still wait."));
    }

    /// <summary>The ordinary look is over, and then six photos come while the finder takes this long.</summary>
    private async Task<StreamRig> TakeSixAsync(TimeSpan takes)
    {
        var rig = new StreamRig(judge: awake =>
        {
            _finder = new PretendSpotter(awake.Clock);
            var book = new StillBook(_finder, new LocalTracker(new TrackLimits(), awake.Clock));
            return new PhotoJudge(book, SpotLimits.Default, new AwakeLog(awake.Log), awake.Clock);
        });
        await rig.MoveAsync();
        _finder.TakesToLook = takes;
        await rig.TakeAsync(6);
        return rig;
    }

    /// <summary>Time passes until the movement's line is in the log.</summary>
    private static Task PassUntilEndedAsync(StreamRig rig) => rig.Follow.Rig.UntilAsync(() =>
    {
        rig.Follow.Rig.Clock.Advance(TimeSpan.FromMilliseconds(100));
        return rig.Ends.Count > 0;
    }, "The line of the movement");
}
