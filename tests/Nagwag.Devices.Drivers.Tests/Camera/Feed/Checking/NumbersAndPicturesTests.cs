using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Warmth;
using Nagwag.Devices.Drivers.Tests.Camera.Pace;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Checking;

/// <summary>
/// Pictures that come without a number and pictures that don't come at all are two different troubles. The first is
/// heat that nobody can tell, the second a camera that has failed.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class NumbersAndPicturesTests
{
    /// <summary>The smallest step of the clock.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>How long pictures may come without a number.</summary>
    private static readonly TimeSpan FiveSeconds = TimeSpan.FromSeconds(5);

    /// <summary>How long an open camera may send no picture.</summary>
    private static readonly TimeSpan LongestQuiet = FeedLimits.Provisional.LongestQuiet;

    /// <summary>The longest a camera's program takes to go once it is told to.</summary>
    private static readonly TimeSpan LongestEnding = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Pictures come without a number, and so far apart that none comes for a while after the fifth second. The camera
    /// is open until then and told to close by the sixth, without waiting for its next picture, because nobody can tell
    /// how warm it is.
    /// </summary>
    [Test]
    public async Task PicturesWithoutANumber_CloseItByTheSixthSecond([Values] bool jumpsTheTimeOfDay)
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        await bench.RunOnAsync(FeedBench.Pace);
        feed.SetSensorCelsius(null);
        feed.SendEvery(TimeSpan.FromSeconds(1.6));

        var early = await CheckedCamera.TimeToItsClosingAsync(bench, FiveSeconds / 2);
        if (jumpsTheTimeOfDay) bench.Clock.Jump(TimeSpan.FromHours(1));
        var closing = await CheckedCamera.TimeToItsClosingAsync(bench, FiveSeconds * 2);
        await OpenCameraWatch.AssertGoneAsync(bench);

        Assert.That(early, Is.Null);
        Assert.That(FiveSeconds / 2 + closing, Is.InRange(FiveSeconds, FiveSeconds + CheckedCamera.Second));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.HeatUnread)));
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>
    /// No picture comes any more, beside a Pi that answers or one that has fallen silent, and whether or not the last
    /// picture had a number. The camera is told to close after 2 seconds, and takes its whole time to go. It has failed
    /// and says so, and owes the usual trial 30 seconds later, not the rest of a camera that nobody can read.
    /// </summary>
    [Test]
    public async Task ACameraThatHangs_IsAFailedOne_WithItsTrialAfterThirtySeconds([Values] bool isThePiSilent,
        [Values] bool saidANumberLast)
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        if (isThePiSilent) bench.Pi.StopAnswering();
        if (!saidANumberLast) feed.SetSensorCelsius(null);
        await bench.RunOnAsync(FeedBench.Pace);
        feed.GoQuiet();
        bench.Port.HoldClosings();

        var closing = await CheckedCamera.TimeToItsClosingAsync(bench, FiveSeconds * 2);
        bench.Clock.Advance(LongestEnding);
        bench.Port.LetClosingsGo();
        await bench.AssertLostAsync();
        var module = await bench.ModuleAsync();
        bench.Clock.Advance(CameraModuleState.FailureHoldOff - Tick);
        bool dueTooSoon = bench.Driver.IsTrialDue;
        bench.Clock.Advance(Tick);
        bool isDue = bench.Driver.IsTrialDue;
        var trial = bench.Driver.TakeTrialAsync(CancellationToken.None);
        if (isThePiSilent) Assert.That(await CameraBench.OutcomeOfAsync(trial), Is.Null, "the trial");
        else await bench.FinishOpeningAsync(trial, opening: 2);

        Assert.That(closing, Is.EqualTo((TimeSpan?)LongestQuiet));
        Assert.That(module,
            Is.EqualTo(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse)));
        Assert.That((dueTooSoon, isDue), Is.EqualTo((false, true)));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(isThePiSilent
            ? SlowedPhotos.Degraded(PartReason.HeatUnread)
            : PartHealth.Ok(DevicePart.CameraModule)));
    }

    /// <summary>
    /// The device stood still for six seconds, and the camera had sent nothing meanwhile. That is a camera that sends
    /// nothing, not one that doesn't say how warm it is.
    /// </summary>
    [Test]
    public async Task ADeviceThatStoodStill_TakesNoPictureForAMissingNumber()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        await bench.RunOnAsync(FeedBench.Pace);
        feed.GoQuiet();

        bench.Clock.Advance(FiveSeconds + CheckedCamera.Second);
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the quiet camera was never closed");
        await OpenCameraWatch.AssertGoneAsync(bench);

        Assert.That(bench.Hardware.Lost?.Failure.Cause, Is.EqualTo(CameraCause.TimedOut));
        Assert.That((await bench.ModuleAsync()).Reason, Is.EqualTo(PartReason.NoResponse));
    }
}
