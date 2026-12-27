using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;
using Nagwag.Devices.Drivers.Tests.Camera.Pace;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Warmth;

/// <summary>
/// Heat that can't be read has a reason of its own in the camera's health, apart from a camera that is too warm and
/// from a photo that came broken. With both chips lost the camera takes no photo, however warm it was before.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HeatInTheHealthTests
{
    /// <summary>Longer than the Pi's last number counts.</summary>
    private static readonly TimeSpan LongAfter = TimeSpan.FromSeconds(50);

    /// <summary>
    /// The Pi's chip goes silent and then a photo comes without a number, on a camera that was cool, too warm by its
    /// own 48 or beside a Pi at 70. Nobody can tell how warm it is, so it is down for that and takes no photo, no scene
    /// read and no trial.
    /// </summary>
    [TestCase(40, 40)]
    [TestCase(48, 40)]
    [TestCase(40, 70)]
    public async Task BothLost_TakesNoPhoto_AndSaysThatNobodyCanTell(double camera, double pi)
    {
        var bench = await FeedBench.RestingAsync();
        bench.Stills.SetSensorCelsius(camera);
        bench.Pi.Say(pi);
        bench.Clock.Advance(SlowedPhotos.Rest);
        Assert.That(await OutcomeOfAPhotoAsync(bench), Is.Null);
        bench.Pi.StopAnswering();
        bench.Clock.Advance(LongAfter);
        bench.Stills.SetSensorCelsius(null);
        Assert.That(await OutcomeOfAPhotoAsync(bench), Is.Null, "the photo that came without a number");

        var photo = await OutcomeOfAPhotoAsync(bench);
        var scene = await CameraBench.OutcomeOfAsync(bench.Driver.ReadSceneLightAsync(CancellationToken.None));
        bench.Clock.Advance(LongAfter);
        await bench.Driver.TakeTrialAsync(CancellationToken.None);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(photo, CameraBench.FailedAsTheModule(PartReason.HeatUnread));
            Assert.That(scene, CameraBench.FailedAsTheModule(PartReason.HeatUnread));
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(
                new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.HeatUnread)));
            Assert.That((bench.Stills.StillsStarted, bench.Port.Openings), Is.EqualTo((2, 1)));
        });
    }

    /// <summary>
    /// The Pi's chip was lost and says 50 again. For 2 minutes nobody trusts that it was cool all the while, so the
    /// camera takes its photos one by one, for the reading that was missing and not for being too warm.
    /// </summary>
    [Test]
    public async Task APiThatIsBack_IsntTrustedYet()
    {
        var bench = await FeedBench.RestingAsync();
        bench.Pi.StopAnswering();
        bench.Clock.Advance(LongAfter);
        bench.Pi.Say(50);

        var photo = await OutcomeOfAPhotoAsync(bench);
        bench.Clock.Advance(TimeSpan.FromSeconds(100));

        Assert.That(photo, Is.Null);
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(
            new PartHealth(DevicePart.CameraModule, PartCondition.Degraded, PartReason.HeatUnread)));
    }

    /// <summary>
    /// A camera that failed and is too warm as well says how it failed, since that is why no photo comes, and one that
    /// was stopped by the heat says the heat, since no trial can come before that is over.
    /// </summary>
    [TestCase(70, PartReason.BadReadings)]
    [TestCase(75, PartReason.Overheated)]
    public async Task AFailureAndTheHeat_AreSaidByWhatHoldsThePhotosUp(double pi, PartReason reason)
    {
        var bench = await FeedBench.RestingAsync();
        bench.Stills.Fail(CameraCause.JpegInvalid);
        Assert.That(await OutcomeOfAPhotoAsync(bench), CameraBench.FailedAsTheModule(PartReason.BadReadings));

        bench.Pi.Say(pi);
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(
            new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, reason)));
        Assert.That(bench.Driver.IsTrialDue, Is.EqualTo(reason is PartReason.BadReadings));
    }

    /// <summary>
    /// A camera that can only take single stills, as the Eye's is, obeys the heat too. While nobody can read the Pi's
    /// chip it says so, and its photos come one in ten seconds.
    /// </summary>
    [Test]
    public async Task ACameraOfSingleStills_WithNoReadingOfThePi_IsSlowed_AndSaysSo()
    {
        var bench = new FeedBench(DrivenCamera.OfSingleStills);
        bench.Pi.StopAnswering();
        bench.Clock.Advance(LongAfter);
        await bench.ProveAsync(bench.Driver.QualifyAsync(CancellationToken.None), opening: 1);

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.HeatUnread)));
        await SlowedPhotos.AssertRefusedAsync(bench, secondsLeft: 10);
        bench.Clock.Advance(SlowedPhotos.Rest);
        await SlowedPhotos.AssertTakenAsync(bench, "ten seconds after the start's");
    }

    /// <summary>What a photo asked of the driver heard, or none when it came.</summary>
    private static Task<Exception?> OutcomeOfAPhotoAsync(FeedBench bench) =>
        CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None));
}
