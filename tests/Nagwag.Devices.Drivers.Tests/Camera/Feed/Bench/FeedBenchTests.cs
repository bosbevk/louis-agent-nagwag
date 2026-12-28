namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;

/// <summary>
/// The bench's clock never runs ahead of the camera's reader, however slow the machine, so a camera that sends is never
/// lost for a silence of the test's own making.
/// </summary>
public sealed class FeedBenchTests
{
    /// <summary>
    /// The machine gives the reader no turn after its next picture. The clock moves on until one picture is sent that
    /// nobody has read, stands still for as long as that lasts, and goes on once the reader does.
    /// </summary>
    [Test]
    public async Task WhileAPictureIsUnread_TheClockStandsStill()
    {
        var (bench, _) = await FeedBench.OpenAsync();
        var ended = new TaskCompletionSource();

        // The read for the second picture has begun, so it is the one after that which is held.
        await FeedBench.AssertBecomesAsync(() => bench.Port.HasDealtWith(1), "the reader never read on");
        bench.Port.HoldReads();
        long began = bench.Clock.GetTimestamp();

        var sending = Task.Run(() => bench.SendPicturesUntilAsync(ended.Task));
        await FeedBench.AssertBecomesAsync(() => bench.Clock.GetElapsedTime(began) >= FeedBench.Pace * 2,
            "the unread picture was never sent");
        await Task.WhenAny(sending, Task.Delay(TimeSpan.FromSeconds(1)));
        var passed = bench.Clock.GetElapsedTime(began);
        var lost = bench.Hardware.Lost;
        bench.Port.LetReadsGo();
        await FeedBench.AssertBecomesAsync(() => bench.Clock.GetElapsedTime(began) > passed, "the clock never went on");
        ended.SetResult();
        await sending;

        Assert.Multiple(() =>
        {
            Assert.That(lost?.Failure, Is.Null);
            Assert.That(passed, Is.EqualTo(FeedBench.Pace * 2));
            Assert.That(bench.Hardware.Lost, Is.Null);
        });
    }

    /// <summary>
    /// Every picture was read, but another thread is still waking the clock's timers and is stuck in one of them. So
    /// the next picture couldn't be sent when it is due, and the clock stands still until that thread goes on.
    /// </summary>
    [Test]
    public async Task WhileTheClockStillWakesSomebody_ItStandsStill()
    {
        var (bench, _) = await FeedBench.OpenAsync();
        await FeedBench.AssertBecomesAsync(() => bench.Port.HasDealtWith(1), "the reader never read on");
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var letGo = new ManualResetEventSlim();
        var waking = Task.Run(() => bench.Clock.CreateTimer(_ =>
        {
            reached.SetResult();
            letGo.Wait();
        }, null, TimeSpan.Zero, Timeout.InfiniteTimeSpan));
        await FeedBench.AssertComesAsync(reached.Task, "nobody was being woken");
        long began = bench.Clock.GetTimestamp();

        // Ended as soon as the clock has moved, so one that runs ahead doesn't run on for hours.
        var ended = new TaskCompletionSource();
        var sending = Task.Run(() => bench.SendPicturesUntilAsync(ended.Task));
        bool ranAhead = SpinWait.SpinUntil(() => bench.Clock.GetElapsedTime(began) > TimeSpan.Zero, FeedBench.Pace);
        if (ranAhead) ended.SetResult();
        letGo.Set();
        await using var timer = await waking;
        await FeedBench.AssertBecomesAsync(() => bench.Clock.GetElapsedTime(began) > TimeSpan.Zero,
            "the clock never went on");
        ended.TrySetResult();
        await sending;

        Assert.That(ranAhead, Is.False, "the clock moved on while it was still waking somebody");
    }

    /// <summary>
    /// The camera's program takes a while to start. The clock stands still until it sends, so the opening's own time
    /// isn't used up by the test, and the opening then has its picture.
    /// </summary>
    [Test]
    public async Task WhileNoCameraSends_TheClockStandsStill()
    {
        var bench = new FeedBench();
        bench.Port.HoldOpenings();
        long began = bench.Clock.GetTimestamp();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);

        var sending = Task.Run(() => bench.SendPicturesUntilAsync(opening));
        await Task.WhenAny(sending, Task.Delay(TimeSpan.FromSeconds(1)));
        var passed = bench.Clock.GetElapsedTime(began);
        bench.Port.LetOpeningsGo();
        await sending;

        Assert.That(passed, Is.EqualTo(TimeSpan.Zero));
        Assert.That(await CameraBench.OutcomeOfAsync(opening), Is.Null);
    }
}
