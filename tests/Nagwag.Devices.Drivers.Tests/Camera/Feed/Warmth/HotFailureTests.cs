using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Tests.Camera.Cooling;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Warmth;

/// <summary>
/// A picture that fails may still say how warm the camera is, and the heat hears it before the camera may be opened
/// again. One that says nothing is only a failure, as it was before.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HotFailureTests
{
    /// <summary>Well over the camera's highest limit.</summary>
    private const double TooHot = 60;

    /// <summary>How a picture can fail and still say how warm the camera is.</summary>
    public enum Failing
    {
        /// <summary>It isn't whole.</summary>
        Broken,

        /// <summary>It doesn't say when it was taken.</summary>
        WithoutTime
    }

    /// <summary>
    /// An open camera's picture fails and says 60. The camera is too hot and not only broken: no trial comes after the
    /// 30 seconds of a broken one, and after ten minutes of rest it takes its one cooling photo.
    /// </summary>
    [Test]
    public async Task AFailedPictureThatIsTooHot_StopsTheCamera_UntilItHasRested([Values] Failing failing)
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();

        Send(feed, failing, TooHot);
        await bench.AssertLostAsync();
        var module = await bench.ModuleAsync();
        StoppedCamera.LetItRest(bench, CameraModuleState.FailureHoldOff);
        await StoppedCamera.AssertNoneIsDueAsync(bench, "after the rest of a camera that only broke");
        StoppedCamera.LetItRest(bench, StoppedCamera.Rest - CameraModuleState.FailureHoldOff);

        Assert.That(module, Is.EqualTo(StoppedCamera.Overheated));
        await StoppedCamera.TakeTheCoolingPhotoAsync(bench);
    }

    /// <summary>
    /// The first picture of an opening fails and says 60. Whoever opens it next is refused for its heat, and no program
    /// is started for them.
    /// </summary>
    [Test]
    public async Task AnOpeningThatFailsTooHot_IsNotTriedAgain([Values] Failing failing)
    {
        var bench = new FeedBench();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);

        Send(await bench.FeedAsync(1), failing, TooHot);
        var first = await FeedBench.CauseOfAsync(opening);
        var next = await CameraBench.OutcomeOfAsync(bench.Hardware.OpenAsync(CancellationToken.None));

        Assert.That(first, Is.EqualTo(CauseOf(failing)));
        Assert.That(next, CameraBench.FailedAsTheModule(PartReason.Overheated));
        Assert.That((bench.Port.Openings, bench.Heat.JudgeNow()), Is.EqualTo((1, (HeatStage?)HeatStage.Stopped)));
    }

    /// <summary>
    /// The program of a picture that failed won't end either. What the picture said of its heat is heard all the same.
    /// </summary>
    [Test]
    public async Task AFailedPictureThatIsTooHot_IsHeard_ThoughItsProgramWontEnd()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        feed.RefuseToEnd();

        Send(feed, Failing.WithoutTime, TooHot);
        await bench.AssertLostAsync();

        Assert.That(bench.Hardware.Lost?.Failure.Cause, Is.EqualTo(CameraCause.Unreapable));
        Assert.That(bench.Heat.JudgeNow(), Is.EqualTo(HeatStage.Stopped));
    }

    /// <summary>
    /// An open camera says 60 and hangs, so no picture ever carries that number. It is lost for sending nothing, and
    /// too hot all the same: no trial comes until it has rested its ten minutes.
    /// </summary>
    [Test]
    public async Task ACameraThatSaysItIsTooHot_AndHangs_IsStopped()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();

        feed.HangAfterSaying(TooHot);
        bench.Clock.Advance(FeedLimits.Provisional.LongestQuiet);
        await bench.AssertLostAsync();
        var module = await bench.ModuleAsync();
        StoppedCamera.LetItRest(bench, CameraModuleState.FailureHoldOff);
        await StoppedCamera.AssertNoneIsDueAsync(bench, "after the rest of a camera that only went quiet");

        Assert.That(bench.Hardware.Lost?.Failure.Cause, Is.EqualTo(CameraCause.TimedOut));
        Assert.That(module, Is.EqualTo(StoppedCamera.Overheated));
    }

    /// <summary>
    /// Each number counts by the camera's own limits. A cool one, none, and one no camera can have change nothing.
    /// </summary>
    [TestCase(50, HeatStage.Stopped)]
    [TestCase(48, HeatStage.Warm)]
    [TestCase(40, HeatStage.Normal)]
    [TestCase(null, HeatStage.Normal)]
    [TestCase(1000, HeatStage.Normal)]
    public async Task WhatAFailedPictureSays_IsJudgedByTheLimits(double? celsius, object expected)
    {
        // The stage is the drivers' own, so a public test takes it as any object.
        var (bench, feed) = await FeedBench.QualifiedAsync();

        Send(feed, Failing.WithoutTime, celsius);
        await bench.AssertLostAsync();

        Assert.That(bench.Heat.JudgeNow(), Is.EqualTo(expected));
    }

    /// <summary>
    /// Openings that fail without a word of the camera's heat are not counted as photos that fell silent, however many
    /// there are, so they hold no later try back.
    /// </summary>
    [Test]
    public async Task OpeningsThatFailInSilence_HoldNoTryBack()
    {
        var bench = new FeedBench();
        bench.Port.FailOpenings(new CaptureFailedException(CameraCause.TimedOut));
        for (int opened = 0; opened <= HeatLimits.MostSilentFailures; opened++)
            await CameraBench.OutcomeOfAsync(bench.Hardware.OpenAsync(CancellationToken.None));

        bench.Pi.StopAnswering();
        bench.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.That(bench.Heat.JudgeNow(), Is.Null, "the Pi can be read still");
        Assert.That(bench.Heat.HoldsBackATry, Is.False);
    }

    /// <summary>Sends a picture that fails this way and says this of the camera's warmth.</summary>
    private static void Send(PretendCameraFeed feed, Failing failing, double? celsius)
    {
        feed.SetSensorCelsius(celsius);
        if (failing is Failing.Broken) feed.SendBroken();
        else feed.SendWithoutTime();
    }

    /// <summary>What a picture that fails this way is told as.</summary>
    private static CameraCause CauseOf(Failing failing) =>
        failing is Failing.Broken ? CameraCause.JpegInvalid : CameraCause.TimeInvalid;
}
