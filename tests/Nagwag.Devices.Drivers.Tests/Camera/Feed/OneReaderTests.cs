using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed;

/// <summary>
/// An open camera is one program with one reader, whoever asks and however often: each caller gets the first picture
/// taken after its call, and one who gives up takes nothing from the others.
/// </summary>
public sealed class OneReaderTests
{
    /// <summary>A hundred pictures come from one opening and one reader, each taken after the one before.</summary>
    [Test]
    public async Task AHundredPictures_ComeFromOneOpening_AndOneReader()
    {
        var (bench, _) = await FeedBench.OpenAsync();

        List<DateTimeOffset?> taken = [];
        for (var number = 1; number <= 100; number++)
        {
            var asked = bench.AskAsync();
            bench.Clock.Advance(FeedBench.Pace);
            taken.Add((await FeedBench.StillOfAsync(asked)).SensorTimeUtc);
        }

        Assert.Multiple(() =>
        {
            Assert.That(taken, Is.Unique.And.Ordered);
            Assert.That(bench.Port.Openings, Is.EqualTo(1));
            Assert.That(bench.Port.Programs, Is.EqualTo(1));
            Assert.That(bench.Port.MostReads, Is.EqualTo(1));
        });
    }

    /// <summary>Five who ask at once wait for the same picture, and are given the very same one.</summary>
    [Test]
    public async Task FiveCallersAtOnce_ShareOneProgram_AndItsNextPicture()
    {
        var (bench, _) = await FeedBench.OpenAsync();
        var asked = Enumerable.Range(0, 5).Select(_ => bench.AskAsync()).ToList();
        bool allWaited = await CameraBench.IsStillWaitingAsync(Task.WhenAny(asked));

        bench.Clock.Advance(FeedBench.Pace);
        List<CameraStill> given = [];
        foreach (var call in asked) given.Add(await FeedBench.StillOfAsync(call));

        Assert.Multiple(() =>
        {
            Assert.That(allWaited, Is.True, "a caller was given a picture before the next one came");
            Assert.That(given, Has.All.SameAs(given[0]));
            Assert.That(given[0].SensorTimeUtc, Is.EqualTo(bench.Clock.GetUtcNow()));
            Assert.That(bench.Port.Openings, Is.EqualTo(1));
            Assert.That(bench.Port.MostReads, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// While nobody asks for a minute the reader goes on taking every picture, so nothing old is waiting when somebody
    /// does ask, and that caller gets the next one.
    /// </summary>
    [Test]
    public async Task AfterAMinuteWithNobodyAsking_TheNextCaller_GetsOneTakenAfterItsCall()
    {
        var (bench, _) = await FeedBench.OpenAsync();
        bench.Clock.Advance(TimeSpan.FromMinutes(1));
        await FeedBench.AssertBecomesAsync(() => bench.Port.HasDealtWith(121), "the reader stopped reading");

        var asked = bench.AskAsync();
        bench.Clock.Advance(FeedBench.Pace);
        var given = await FeedBench.StillOfAsync(asked);

        Assert.Multiple(() =>
        {
            Assert.That(given.SensorTimeUtc, Is.EqualTo(bench.Clock.GetUtcNow()));
            Assert.That(bench.Port.Openings, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A picture taken before the call is skipped however late it arrives, and so is one that came so soon after the
    /// call that its exposure may have begun before it. The first one a whole exposure later is given.
    /// </summary>
    [Test]
    public async Task APictureCounts_OnlyAWholeExposureAfterTheCall()
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        feed.GoQuiet();
        long called = bench.Clock.GetTimestamp();
        var asked = bench.AskAsync();
        bench.Clock.Advance(TimeSpan.FromSeconds(1));
        var exposure = FeedLimits.Provisional.LongestExposure;

        feed.SendTakenAt(called - 1);
        feed.SendTakenAt(called);
        feed.SendTakenAt(bench.After(called, exposure - TimeSpan.FromMilliseconds(1)));
        await FeedBench.AssertBecomesAsync(() => bench.Port.HasDealtWith(4), "the reader stopped reading");
        bool stillWaiting = !asked.IsCompleted;
        feed.SendTakenAt(bench.After(called, exposure));
        var given = await FeedBench.StillOfAsync(asked);

        Assert.Multiple(() =>
        {
            Assert.That(exposure, Is.EqualTo(TimeSpan.FromMilliseconds(120)));
            Assert.That(stillWaiting, Is.True, "a picture from too early was given");
            Assert.That(given.SensorTimeUtc, Is.EqualTo(bench.TimeOf(bench.After(called, exposure))));
        });
    }

    /// <summary>Who asked first and who asked later may each need a different picture, and each gets its own.</summary>
    [Test]
    public async Task TwoWhoAskedAtDifferentMoments_EachGetTheirOwnFirstPicture()
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        feed.GoQuiet();
        var first = bench.AskAsync();
        bench.Clock.Advance(TimeSpan.FromMilliseconds(200));
        long between = bench.Clock.GetTimestamp();
        var second = bench.AskAsync();
        bench.Clock.Advance(TimeSpan.FromMilliseconds(200));
        long after = bench.Clock.GetTimestamp();

        feed.SendTakenAt(between);
        var forTheFirst = await FeedBench.StillOfAsync(first);
        bool secondWaits = !second.IsCompleted;
        feed.SendTakenAt(after);
        var forTheSecond = await FeedBench.StillOfAsync(second);

        Assert.Multiple(() =>
        {
            Assert.That(forTheFirst.SensorTimeUtc, Is.EqualTo(bench.TimeOf(between)));
            Assert.That(secondWaits, Is.True);
            Assert.That(forTheSecond.SensorTimeUtc, Is.EqualTo(bench.TimeOf(after)));
        });
    }

    /// <summary>One caller who gives up ends its own wait at once, and the others still get their picture.</summary>
    [Test]
    public async Task ACallerWhoGivesUp_EndsOnlyItsOwnWait()
    {
        var (bench, _) = await FeedBench.OpenAsync();
        using var callOff = new CancellationTokenSource();
        var before = bench.AskAsync();
        var leaving = bench.AskAsync(callOff.Token);
        var after = bench.AskAsync();

        await callOff.CancelAsync();
        var left = await CameraBench.OutcomeOfAsync(leaving);
        bool othersWait = !before.IsCompleted && !after.IsCompleted;
        bench.Clock.Advance(FeedBench.Pace);
        await FeedBench.StillOfAsync(before);
        await FeedBench.StillOfAsync(after);

        Assert.Multiple(() =>
        {
            Assert.That(left, Is.InstanceOf<OperationCanceledException>());
            Assert.That(othersWait, Is.True);
            Assert.That(bench.Port.Openings, Is.EqualTo(1));
            Assert.That(bench.Port.Programs, Is.EqualTo(1));
            Assert.That(bench.Hardware.Lost, Is.Null);
        });
    }

    /// <summary>
    /// A call already given up when it is made waits for nothing and opens nothing, whatever it was asked for.
    /// </summary>
    [Test]
    public async Task ACallAlreadyGivenUp_EndsAtOnce_AndOpensNothing()
    {
        var bench = new FeedBench();
        var givenUp = new CancellationToken(canceled: true);

        Exception?[] heard =
        [
            await CameraBench.OutcomeOfAsync(bench.AskAsync(givenUp)),
            await CameraBench.OutcomeOfAsync(bench.Hardware.ProveAsync(givenUp)),
            await CameraBench.OutcomeOfAsync(bench.Hardware.OpenAsync(givenUp))
        ];

        Assert.Multiple(() =>
        {
            Assert.That(heard, Has.All.InstanceOf<OperationCanceledException>());
            Assert.That(bench.Port.Openings, Is.Zero);
        });
    }
}
