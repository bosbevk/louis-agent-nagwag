using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;
using Nagwag.Devices.Drivers.Tests.Camera.Pace;

namespace Nagwag.Devices.Drivers.Tests.Camera.Cooling;

/// <summary>
/// The heat of a camera of single stills changes in the middle of something: between the driver's yes and the still,
/// or while a photo is under way. Nothing begins on a yes that no longer holds.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HeatInTheMiddleTests
{
    /// <summary>
    /// The driver has let a caller's photo or a trial in, and right then the Pi is read too hot. No still is started,
    /// the camera says it is too hot, and none of it is held against it as a failed photo.
    /// </summary>
    [Test]
    public async Task ReadTooHot_JustAfterItWasLetIn_NoStillIsStarted([Values] bool isATrial)
    {
        var (bench, hooked, driver) = await HookedAsync();
        if (isATrial) await FailAndRestAsync(bench, driver);
        int stills = bench.Stills.StillsStarted;
        int notes = bench.Journal.Notes.Count;

        // A caller is asked about once, and a trial twice, before the driver counts the photo as begun.
        int looks = 0;
        hooked.BeforeALook = () =>
        {
            if (++looks == (isATrial ? 3 : 2)) bench.Pi.Say(HeatLimits.Highest.Pi.Stop);
        };
        Task photo = isATrial
            ? driver.TakeTrialAsync(CancellationToken.None)
            : driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        var heard = await CameraBench.OutcomeOfAsync(photo);

        Assert.That(heard, CameraBench.FailedAsTheModule(PartReason.Overheated));
        Assert.That(bench.Stills.StillsStarted, Is.EqualTo(stills));
        Assert.That(await driver.CheckHealthAsync(CancellationToken.None),
            Is.EqualTo(new[] { StoppedCamera.Overheated }));
        Assert.That(bench.Journal.Findings.Skip(notes), Has.None.EqualTo(CameraFinding.StillFailed));
    }

    /// <summary>
    /// While the camera takes its cooling photo, somebody asks for one. They hear that it is too hot, and there is one
    /// still in all.
    /// </summary>
    [Test]
    public async Task ACallerDuringTheCoolingPhoto_IsRefused()
    {
        var bench = await StoppedCamera.StoppedByThePiAsync(DrivenCamera.OfSingleStills);
        StoppedCamera.LetItRest(bench, StoppedCamera.Rest);
        int stills = bench.Stills.StillsStarted;
        var held = bench.Stills.Hold();
        var cooling = bench.Driver.TakeTrialAsync(CancellationToken.None);
        await CameraBench.ReachedAsync(held);

        var caller = await bench.OutcomeOfAPhotoAsync();
        held.Release();

        Assert.That(caller, CameraBench.FailedAsTheModule(PartReason.Overheated));
        Assert.That(await CameraBench.OutcomeOfAsync(cooling), Is.Null);
        Assert.That(bench.Stills.StillsStarted, Is.EqualTo(stills + 1));
    }

    /// <summary>
    /// A cool photo is under way as the watch over the heat hangs, and it ends when nobody has watched for too long.
    /// Its caller gets it, and its cool number doesn't make the camera well: the next one waits ten seconds.
    /// </summary>
    [Test]
    public async Task APhotoThatEndsAfterTheWatchHasGone_LeavesTheCameraSlowed()
    {
        var bench = await FeedBench.RestingAsync(DrivenCamera.OfSingleStills);
        var held = bench.Stills.Hold();
        var photo = bench.OutcomeOfAPhotoAsync();
        await CameraBench.ReachedAsync(held);
        bench.Pi.GetStuck(StuckRound.AfterItsReading);
        bench.Clock.Advance(TimeSpan.FromSeconds(33));
        held.Release();

        Assert.That(await photo, Is.Null);
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.HeatUnread)));
        await SlowedPhotos.AssertRefusedAsync(bench, secondsLeft: 10);
    }

    /// <summary>A camera of single stills that is well, its driver standing on it through hooks.</summary>
    private static async Task<(FeedBench Bench, HookedCamera Hooked, CameraDriver Driver)> HookedAsync()
    {
        var bench = new FeedBench(DrivenCamera.OfSingleStills);
        var hooked = new HookedCamera(bench.Stills);
        var driver = new CameraDriver(hooked, QuietWatch.BuildOver(bench.Heat), bench.Journal, bench.Clock);
        bench.Journal.Follow(driver);
        Assert.That(await CameraBench.OutcomeOfAsync(driver.QualifyAsync(CancellationToken.None)), Is.Null);
        return (bench, hooked, driver);
    }

    /// <summary>One photo fails, and the camera rests until its trial is due.</summary>
    private static async Task FailAndRestAsync(FeedBench bench, CameraDriver driver)
    {
        bench.Stills.Fail(CameraCause.ExitFailed);
        var photo = driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        Assert.That(await CameraBench.OutcomeOfAsync(photo), CameraBench.FailedAsTheModule(PartReason.HardwareFault));
        bench.Stills.Mend();
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        Assert.That(driver.IsTrialDue, Is.True, "a trial is due first");
    }
}
