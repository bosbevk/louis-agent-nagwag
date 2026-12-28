using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Warmth;

namespace Nagwag.Devices.Drivers.Tests.Camera.Pace;

/// <summary>
/// A camera that is too warm, or whose warmth nobody can tell, takes one photo in ten seconds, whoever asks. Who comes
/// earlier hears how long is left, and nothing is held against the camera for that.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0006-what-nagwag-may-do-alone.md">decision record 0006: what Nagwag may do alone</seealso>
public sealed class SlowerPaceTests
{
    /// <summary>Whose photo came first.</summary>
    public enum First
    {
        /// <summary>A caller's.</summary>
        Caller,

        /// <summary>The trial that a failed still owed.</summary>
        Trial,

        /// <summary>The one that proves the camera at the start.</summary>
        Start
    }

    /// <summary>
    /// The first photo was a caller's, a trial's or the start's own. A caller 9 seconds after it is told 1 second and
    /// gets no still, the camera is as well as before, and at 10 seconds the photo comes.
    /// </summary>
    [Test]
    public async Task ASecondPhotoInsideTenSeconds_IsRefused_WhoeverTookTheFirst([Values] DrivenCamera camera,
        [Values] First first)
    {
        var bench = await AfterAPhotoAsync(camera, first);
        bench.Clock.Advance(SlowedPhotos.Rest - SlowedPhotos.Second);

        await SlowedPhotos.AssertRefusedAsync(bench, secondsLeft: 1);

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.Overheated)));
        bench.Clock.Advance(SlowedPhotos.Second);
        await SlowedPhotos.AssertTakenAsync(bench, "the photo at 10 s");
    }

    /// <summary>
    /// An open camera refuses a picture with settings of its own, and is then closed and too warm. No photo was taken,
    /// so no rest began, and the next one comes at once.
    /// </summary>
    [Test]
    public async Task APictureAnOpenCameraRefused_BeginsNoRest()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        await bench.RunOnAsync(SlowedPhotos.Rest);
        var closer = new PictureRequest { Framing = new PictureFraming { Width = 1536 } };
        var refused = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(closer, CancellationToken.None));
        Assert.That(refused, Is.TypeOf<ArgumentOutOfRangeException>());

        await OpenCameraWatch.AssertGoneAsync(bench);
        bench.Pi.Say(HeatLimits.Highest.Pi.Warm);

        await SlowedPhotos.AssertTakenAsync(bench, "the photo right after the refusal");
    }

    /// <summary>A photo that looks for focus inside the usual time rests as long as any other.</summary>
    [Test]
    public async Task ASlowedPhotoThatLooksForFocus_RestsTheSameTenSeconds()
    {
        var bench = await SlowedPhotos.TooWarmAndRestedAsync(DrivenCamera.OfSingleStills);
        var focus = new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Normal) { KeepsTheUsualTime = true };
        var searching = new PictureRequest { Focus = focus };
        await bench.Driver.CaptureAsync(searching, CancellationToken.None);
        bench.Clock.Advance(SlowedPhotos.Rest - SlowedPhotos.Second);

        var early = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(searching, CancellationToken.None));
        bench.Clock.Advance(SlowedPhotos.Second);
        var due = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(searching, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(early, SlowedPhotos.TooSoon(secondsLeft: 1));
            Assert.That(due, Is.Null);
        });
    }

    /// <summary>
    /// One reading is lost, the Pi's or the camera's own. The open camera closes, and single photos come no closer
    /// together than from one that is too warm, though nothing was read too warm.
    /// </summary>
    [Test]
    public async Task OneReadingLost_IsSlowedTheSame([Values] bool isThePis)
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        if (isThePis)
            bench.Pi.StopAnswering();
        else
            feed.SetSensorCelsius(null);
        bench.Stills.SetSensorCelsius(isThePis ? 40 : null);
        var closing = await OpenCameraWatch.TimeToItsClosingAsync(bench, TimeSpan.FromMinutes(1));
        Assert.That(closing, Is.Not.Null, "it is open still");
        await OpenCameraWatch.AssertGoneAsync(bench);
        bench.Clock.Advance(SlowedPhotos.Rest);
        await SlowedPhotos.AssertTakenAsync(bench, "the first photo");

        bench.Clock.Advance(SlowedPhotos.Rest - SlowedPhotos.Second);
        await SlowedPhotos.AssertRefusedAsync(bench, secondsLeft: 1);
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.HeatUnread)));

        bench.Clock.Advance(SlowedPhotos.Second);
        await SlowedPhotos.AssertTakenAsync(bench, "the photo at 10 s");
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>
    /// The board's time of day jumps an hour on or back between two photos. The ten seconds are the same ten, to the
    /// tick.
    /// </summary>
    [Test]
    public async Task TheTenSeconds_AreCountedToTheTick_WhateverTheTimeOfDayDoes([Values(-1, 0, 1)] int hours)
    {
        var bench = await SlowedPhotos.TooWarmAndRestedAsync();
        await SlowedPhotos.AssertTakenAsync(bench, "the first photo");
        bench.Clock.Jump(TimeSpan.FromHours(hours));

        bench.Clock.Advance(SlowedPhotos.Rest - TimeSpan.FromTicks(1));
        await SlowedPhotos.AssertRefusedAsync(bench, secondsLeft: 1);

        bench.Clock.Advance(TimeSpan.FromTicks(1));
        await SlowedPhotos.AssertTakenAsync(bench, "the photo at 10 s");
    }

    /// <summary>
    /// A photo takes 4 seconds, and the next is asked for 10.5 seconds after that one was. The camera has rested for
    /// 6.5 seconds only.
    /// </summary>
    [Test]
    public async Task TheTenSeconds_CountFromThePhotosEnd()
    {
        var bench = await SlowedPhotos.TooWarmAndRestedAsync();
        var held = bench.Stills.Hold();
        var photo = bench.OutcomeOfAPhotoAsync();
        await CameraBench.ReachedAsync(held);
        bench.Clock.Advance(TimeSpan.FromSeconds(4));
        held.Release();
        Assert.That(await photo, Is.Null, "the photo of 4 seconds");

        bench.Clock.Advance(TimeSpan.FromSeconds(6.5));

        await SlowedPhotos.AssertRefusedAsync(bench, secondsLeft: 4);
    }

    /// <summary>With less than a second left a caller is told one second, never none.</summary>
    [Test]
    public async Task LessThanASecondLeft_IsSaidAsOne()
    {
        var bench = await SlowedPhotos.TooWarmAndRestedAsync();
        await SlowedPhotos.AssertTakenAsync(bench, "the first photo");

        bench.Clock.Advance(TimeSpan.FromSeconds(9.2));

        await SlowedPhotos.AssertRefusedAsync(bench, secondsLeft: 1);
    }

    /// <summary>
    /// One photo was let in and hasn't reached the camera yet as two more are asked for. They hear that the camera is
    /// busy, and one still is taken in all.
    /// </summary>
    [Test]
    public async Task OnePhotoUnderWay_AndTwoMoreAsked_IsOneStillInAll([Values] DrivenCamera camera)
    {
        var bench = await FeedBench.RestingAsync(camera);
        var letIn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Queue<Task> before = new([letIn.Task]);
        var hooked = new HookedCamera(camera is DrivenCamera.OfSingleStills ? bench.Stills : bench.Hardware)
        {
            BeforeAStill = () => before.TryDequeue(out var held) ? held : Task.CompletedTask
        };
        var driver = new CameraDriver(hooked, QuietWatch.BuildOver(bench.Heat), bench.Journal, bench.Clock);
        await bench.ProveAsync(driver.QualifyAsync(CancellationToken.None), opening: 2);
        int stills = bench.Stills.StillsStarted;
        bench.Pi.Say(70);
        bench.Clock.Advance(SlowedPhotos.Rest);

        var first = driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        Exception?[] others =
        [
            await CameraBench.OutcomeOfAsync(driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None)),
            await CameraBench.OutcomeOfAsync(driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None))
        ];
        letIn.SetResult();
        var taken = await CameraBench.OutcomeOfAsync(first);
        var after = await CameraBench.OutcomeOfAsync(
            driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(bench.Stills.StillsStarted, Is.EqualTo(stills + 1));
            Assert.That(others, Is.All.TypeOf<CameraBusyException>());
            Assert.That(taken, Is.Null, "the first photo");
            Assert.That(after, SlowedPhotos.TooSoon(10), "asked as it came");
        });
    }

    /// <summary>
    /// The camera is slowed and nobody asks for a photo for eight hours. Its health is read, a look is had at its light
    /// and at its power, and the trials' round comes by, and it takes none.
    /// </summary>
    [Test]
    public async Task NobodyAsks_ForEightHours_AndNoPhotoIsTaken()
    {
        var bench = await SlowedPhotos.TooWarmAsync();

        for (var passed = TimeSpan.Zero; passed < TimeSpan.FromHours(8); passed += SlowedPhotos.Rest)
        {
            bench.Clock.Advance(SlowedPhotos.Rest);
            bench.LookAtThePower(CameraPowerStatus.Off);
            await bench.Driver.ReadSceneLightAsync(CancellationToken.None);
            await bench.Driver.TakeTrialAsync(CancellationToken.None);
            await bench.ModuleAsync();
        }

        Assert.That((bench.Stills.StillsStarted, bench.Port.Openings), Is.EqualTo((0, 1)), "the start's opening alone");
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.Overheated)));
    }

    /// <summary>A camera that is cool takes two photos a second apart, as ever.</summary>
    [Test]
    public async Task ACoolCamera_TakesTwoPhotosASecondApart()
    {
        var bench = await FeedBench.RestingAsync();

        await SlowedPhotos.AssertTakenAsync(bench, "the first photo");
        bench.Clock.Advance(SlowedPhotos.Second);
        await SlowedPhotos.AssertTakenAsync(bench, "the photo a second later");

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
    }

    /// <summary>
    /// How light it is may be asked inside the ten seconds too. It takes no still, so it is never refused for the pace,
    /// and answers that it can't tell.
    /// </summary>
    [Test]
    public async Task ALookAtTheLight_InsideTheTenSeconds_IsNoPhoto()
    {
        var bench = await SlowedPhotos.TooWarmAndRestedAsync();
        await SlowedPhotos.AssertTakenAsync(bench, "the first photo");
        bench.Clock.Advance(SlowedPhotos.Second);

        var look = bench.Driver.ReadSceneLightAsync(CancellationToken.None);

        Assert.That(await CameraBench.OutcomeOfAsync(look), Is.Null);
        Assert.That(await look, Is.EqualTo(SceneLight.Unknown));
        Assert.That(bench.Stills.StillsStarted, Is.EqualTo(1));
        await SlowedPhotos.AssertRefusedAsync(bench, secondsLeft: 9);
    }

    /// <summary>A camera that is too warm to be open, just as this photo has ended.</summary>
    private static async Task<FeedBench> AfterAPhotoAsync(DrivenCamera camera, First first)
    {
        if (first is First.Start) return await SlowedPhotos.TooWarmAsync(camera);

        var bench = await SlowedPhotos.TooWarmAndRestedAsync(camera);
        int stills = bench.Stills.StillsStarted;
        if (first is First.Caller)
        {
            await SlowedPhotos.AssertTakenAsync(bench, "the first photo");
            return bench;
        }

        bench.Stills.Fail(CameraCause.ExitFailed);
        Assert.That(await bench.OutcomeOfAPhotoAsync(), CameraBench.FailedAsTheModule(PartReason.HardwareFault));
        bench.Stills.Mend();
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        Assert.That(await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None)), Is.Null);
        Assert.That(bench.Stills.StillsStarted, Is.EqualTo(stills + 2), "the failed still and its trial");
        return bench;
    }
}
