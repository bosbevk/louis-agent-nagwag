using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Failing;

/// <summary>
/// An open camera that stops sending is lost once it was quiet for its limit, though its program still runs. Each
/// picture gives it that whole time again, and sending too fast is never a failure.
/// </summary>
public sealed class QuietCameraTests
{
    /// <summary>The smallest step of the clock.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>How long an open camera may be quiet.</summary>
    private static readonly TimeSpan LongestQuiet = FeedLimits.Provisional.LongestQuiet;

    /// <summary>
    /// The camera goes quiet with three waiting. A tick before its limit nothing happens. At it the program is ended,
    /// and once it is gone all three hear that nothing came, and the camera is lost for it.
    /// </summary>
    [Test]
    public async Task ACameraThatGoesQuiet_IsLostAtItsLimit_NotATickBefore()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        await bench.RunOnAsync(FeedBench.Pace);
        feed.GoQuiet();
        bench.Port.HoldClosings();
        Task[] waiting =
        [
            bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None),
            bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None),
            bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None)
        ];

        bench.Clock.Advance(LongestQuiet - Tick);
        bool endedTooSoon = !await CameraBench.IsStillWaitingAsync(bench.Port.ClosingReached);
        bench.Clock.Advance(Tick);
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the quiet program was never ended");
        bool waitedForTheEnd = await CameraBench.IsStillWaitingAsync(Task.WhenAny(waiting));
        bench.Port.LetClosingsGo();
        List<Exception?> heard = [];
        foreach (var call in waiting) heard.Add(await CameraBench.OutcomeOfAsync(call));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(endedTooSoon, Is.False);
            Assert.That(waitedForTheEnd, Is.True, "somebody heard it before the program was gone");
            Assert.That(heard, Has.All.Matches(CameraBench.FailedAsTheModule(PartReason.NoResponse)));
            Assert.That(bench.Hardware.Lost?.Failure.Cause, Is.EqualTo(CameraCause.TimedOut));
            Assert.That(bench.Port.Programs, Is.Zero);
            Assert.That((await bench.ModuleAsync()).Reason, Is.EqualTo(PartReason.NoResponse));
        });
    }

    /// <summary>
    /// A camera that sends each picture just inside its limit stays open, however long that goes on, since every
    /// picture starts the time again.
    /// </summary>
    [Test]
    public async Task ACameraThatSendsJustInTime_StaysOpen()
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        var pace = LongestQuiet - Tick;
        feed.SendEvery(pace);
        int read = bench.Port.PicturesRead;

        for (var number = 1; number <= 5; number++)
        {
            bench.Clock.Advance(pace);
            await FeedBench.AssertBecomesAsync(() => bench.Port.HasDealtWith(read + number),
                $"picture {number} was never read");
        }

        Assert.That(bench.Hardware.Lost, Is.Null);
        Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 1)));
    }

    /// <summary>
    /// A camera that sends far too fast has every picture taken and is never lost for it, and whoever asks still gets
    /// the first one taken after the call.
    /// </summary>
    [Test]
    public async Task ACameraThatSendsTooFast_IsNoFailure()
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        feed.SendEvery(TimeSpan.FromMilliseconds(1));
        int read = bench.Port.PicturesRead;
        bench.Clock.Advance(FeedBench.Pace);
        await FeedBench.AssertBecomesAsync(() => bench.Port.HasDealtWith(read + 500), "a picture was never read");

        long called = bench.Clock.GetTimestamp();
        var asked = bench.AskAsync();
        bench.Clock.Advance(FeedBench.Pace);
        var still = await FeedBench.StillOfAsync(asked);

        Assert.Multiple(() =>
        {
            Assert.That(still.SensorTimeUtc,
                Is.EqualTo(bench.TimeOf(bench.After(called, FeedLimits.Provisional.LongestExposure))));
            Assert.That(bench.Hardware.Lost, Is.Null);
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 1)));
        });
    }
}
