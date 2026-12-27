using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Warmth;
using Nagwag.Devices.Drivers.Tests.Camera.Pace;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Closing;

/// <summary>
/// A camera whose program won't end, or that stays on after it, is down until it was seen switched off and a photo
/// taken after that came back.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class CameraThatWontCloseTests
{
    /// <summary>What a camera that can't be closed says of itself.</summary>
    private static readonly PartHealth WontClose =
        new(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.CannotClose);

    /// <summary>How far apart the looks at its power are.</summary>
    private static readonly TimeSpan Round = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Too warm, the open camera is told to end and never does. For an hour nothing opens and no still is taken,
    /// whoever asks for whatever, and that it can't be closed is said before any heat, and by a stopped driver too.
    /// </summary>
    [Test]
    public async Task AProgramThatNeverGoes_HoldsEverythingBack([Values(40, 70, 75)] double piAfter)
    {
        var (bench, _) = await StuckAsync(isTooWarm: true);
        bench.Pi.Say(piAfter);

        for (int minute = 0; minute < 60; minute++)
        {
            bench.Clock.Advance(TimeSpan.FromMinutes(1));
            bench.LookAtThePower(CameraPowerStatus.On);
            Assert.That(await bench.OutcomeOfAPhotoAsync(), CameraBench.FailedAsTheModule(PartReason.CannotClose));
            foreach (var question in Enum.GetValues<Question>())
                Assert.That(await CameraBench.OutcomeOfAsync(bench.AskAsync(question)), Is.Not.Null);
            await AssertNoTrialAsync(bench);
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(WontClose));
        }

        Assert.That((bench.Port.Openings, bench.Port.MostPrograms, bench.Stills.StillsStarted), Is.EqualTo((1, 1, 0)));
        var stopping = await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(CancellationToken.None));
        Assert.That(stopping, CameraBench.FailedAsTheModule(PartReason.CannotClose));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(WontClose));
    }

    /// <summary>
    /// Once the camera is seen off it still isn't well: 30 seconds after that one trial photo is due, and only that
    /// photo makes it so. Then photos come again.
    /// </summary>
    [Test]
    public async Task SeenOff_ItOwesOneTrial_AndOnlyThatClearsIt([Values] bool theProgramWasStuck)
    {
        var bench = theProgramWasStuck ? await StuckAndGoneAsync() : await LeftOnAsync();
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(WontClose));

        bench.LookAtThePower(CameraPowerStatus.Off);
        var early = bench.Driver.IsTrialDue;
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        Assert.That((early, await bench.ModuleAsync()), Is.EqualTo((false, WontClose)), "off, and not tried yet");

        await bench.FinishOpeningAsync(bench.Driver.TakeTrialAsync(CancellationToken.None), opening: 2);

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        Assert.That(await bench.OutcomeOfAPhotoAsync(), Is.Null);
        Assert.That((bench.Port.Openings, bench.Stills.StillsStarted), Is.EqualTo((2, 1)));
    }

    /// <summary>
    /// Its program goes at last and the camera stays on, or nobody can tell, or nobody looks. It is not closed, so ten
    /// minutes later no trial was taken.
    /// </summary>
    [TestCase(CameraPowerStatus.On)]
    [TestCase(CameraPowerStatus.NotKnown)]
    [TestCase(null)]
    public async Task TheProgramsEnd_IsntEnough(CameraPowerStatus? seen)
    {
        var bench = await StuckAndGoneAsync();
        for (var passed = Round; passed <= TimeSpan.FromMinutes(10); passed += Round)
        {
            bench.Clock.Advance(Round);
            if (seen is { } power) bench.LookAtThePower(power);
            await AssertNoTrialAsync(bench);
        }

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(WontClose));
        Assert.That((bench.Port.Openings, bench.Stills.StillsStarted), Is.EqualTo((1, 0)));
        Assert.That(bench.Journal.Findings.Count(finding => finding is CameraFinding.StaysOn),
            Is.EqualTo(seen is CameraPowerStatus.On ? 1 : 0));
    }

    /// <summary>
    /// The trial after it was seen off fails, or its caller leaves. The camera is as down as before, and owes the next
    /// one.
    /// </summary>
    [Test]
    public async Task ATrialThatDoesntComeBack_ClearsNothing([Values] bool isCalledOff)
    {
        var bench = await LeftOnAsync();
        bench.LookAtThePower(CameraPowerStatus.Off);
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);

        // Warm, the trial is a single still, which a test can hold and fail.
        bench.Pi.Say(70);
        using var callOff = new CancellationTokenSource();
        var held = bench.Stills.Hold();
        var trial = bench.Driver.TakeTrialAsync(callOff.Token);
        await CameraBench.ReachedAsync(held);
        if (isCalledOff)
            await callOff.CancelAsync();
        else
            held.Fail(CameraCause.JpegInvalid);
        Assert.That(await CameraBench.OutcomeOfAsync(trial), Is.Not.Null);

        var after = await bench.ModuleAsync();
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);

        Assert.That(after.Reason, Is.EqualTo(isCalledOff ? PartReason.CannotClose : PartReason.BadReadings));
        Assert.That(after.Condition, Is.EqualTo(PartCondition.Unavailable));
        Assert.That(bench.Driver.IsTrialDue, Is.True);
    }

    /// <summary>
    /// Somebody waits for the open camera's next picture as the camera turns too warm and closes. They hear that at
    /// once, though the program takes its time to end, and nothing of it is held against the camera.
    /// </summary>
    [Test]
    public async Task APictureThatWaitsAsItCloses_HearsSo_AndIsNoFailure()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        bench.Port.HoldClosings();
        var picture = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);

        bench.Pi.Say(70);
        bench.Clock.Advance(FeedBench.Pace);
        var heard = await CameraBench.OutcomeOfAsync(picture);
        bench.Port.LetClosingsGo();
        await OpenCameraWatch.AssertGoneAsync(bench);
        bench.Clock.Advance(CameraModuleState.FailureHoldOff * 2);

        Assert.That(heard, SlowedPhotos.TooSoon(10));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(
            new PartHealth(DevicePart.CameraModule, PartCondition.Degraded, PartReason.Overheated)));
        Assert.That((bench.Driver.IsTrialDue, bench.Stills.StillsStarted), Is.EqualTo((false, 0)));
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>
    /// Asks for the trial as the service does, and sees it come back with nothing. One that opened the camera after all
    /// would wait for a picture nobody sends, and that wait is bounded.
    /// </summary>
    private static async Task AssertNoTrialAsync(FeedBench bench) =>
        Assert.That(await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None)), Is.Null);

    /// <summary>An open camera that was told to end, because it was too warm or on purpose, and won't.</summary>
    private static async Task<(FeedBench Bench, PretendCameraFeed Feed)> StuckAsync(bool isTooWarm)
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        feed.RefuseToEnd();
        if (isTooWarm)
        {
            bench.Pi.Say(70);
            bench.Clock.Advance(FeedBench.Pace);
            await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the heat never closed it");
        }

        Assert.That(await FeedBench.CauseOfAsync(bench.Hardware.CloseAsync()), Is.EqualTo(CameraCause.Unreapable));
        return (bench, feed);
    }

    /// <summary>A cool camera that was closed on purpose, its program gone only five minutes later.</summary>
    private static async Task<FeedBench> StuckAndGoneAsync()
    {
        var (bench, feed) = await StuckAsync(isTooWarm: false);
        bench.Clock.Advance(TimeSpan.FromMinutes(5));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(WontClose), "while it is there");
        bench.Port.LetStuckProgramGo(feed);
        return bench;
    }

    /// <summary>A camera whose program ended well, and that is still on 10 seconds later.</summary>
    private static async Task<FeedBench> LeftOnAsync()
    {
        var bench = await FeedBench.RestingAsync();
        bench.Clock.Advance(Round);
        bench.LookAtThePower(CameraPowerStatus.On);
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(WontClose), "10 seconds after its program");
        return bench;
    }
}
