using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Pace;

/// <summary>
/// Single photos of a camera at rest beside a cool Pi, where one comes without saying how warm the camera is. Nothing
/// follows a single photo, so that counts as a lost reading at once.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class PhotosWithoutANumberTests
{
    /// <summary>
    /// The start's own photo has no number. The start works, and the camera is slowed from then on, until a photo has
    /// one.
    /// </summary>
    [Test]
    public async Task TheStartsPhoto_HasNone_AndTheNextWaitsItsTenSeconds()
    {
        var bench = new FeedBench();
        var qualifying = bench.Driver.QualifyAsync(CancellationToken.None);
        (await bench.FeedAsync(1)).SetSensorCelsius(null);
        await bench.FinishOpeningAsync(qualifying, opening: 1);
        bench.Stills.SetSensorCelsius(null);

        await AssertSlowedAsync(bench);
    }

    /// <summary>
    /// A photo said 40, and the next says nothing, or a number no camera can have. Its caller is given it all the same,
    /// and the camera is slowed.
    /// </summary>
    [Test]
    public async Task ALaterPhoto_HasNone_IsGivenAllTheSame_AndSlowsTheCamera([Values(null, 0.0, 128.0)] double? said)
    {
        await AssertSlowedAsync(await AfterALostNumberAsync(said));
    }

    /// <summary>The number is back, and is cool: the camera is well, and takes two photos a second apart.</summary>
    [Test]
    public async Task ACoolNumberAfterThat_EndsIt()
    {
        var bench = await AfterALostNumberAsync(null);
        bench.Stills.SetSensorCelsius(40);
        bench.Clock.Advance(SlowedPhotos.Rest);
        await SlowedPhotos.AssertTakenAsync(bench, "the photo that says 40");

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        bench.Clock.Advance(SlowedPhotos.Second);
        await SlowedPhotos.AssertTakenAsync(bench, "the photo a second later");
    }

    /// <summary>The number is back, and is too warm: the camera says that now, and stays as slow.</summary>
    [Test]
    public async Task AWarmNumberAfterThat_KeepsItSlowed()
    {
        var bench = await AfterALostNumberAsync(null);
        bench.Stills.SetSensorCelsius(48);
        bench.Clock.Advance(SlowedPhotos.Rest);
        await SlowedPhotos.AssertTakenAsync(bench, "the photo that says 48");

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.Overheated)));
        bench.Clock.Advance(SlowedPhotos.Second);
        await SlowedPhotos.AssertRefusedAsync(bench, secondsLeft: 9);
    }

    /// <summary>
    /// A photo that said 40, and then one that comes whole and says nothing, though its caller had left. It was taken
    /// all the same, so it is a lost reading, and the camera is slowed.
    /// </summary>
    [Test]
    public async Task AWholePhotoWithoutANumber_WhoseCallerLeft_IsALostReading()
    {
        var bench = await FeedBench.RestingAsync();
        await SlowedPhotos.AssertTakenAsync(bench, "the photo that says 40");
        bench.Stills.SetSensorCelsius(null);
        using var caller = new CancellationTokenSource();
        var held = bench.Stills.HoldPastItsCallOff();
        var photo = bench.Driver.CaptureAsync(PictureRequest.Usual, caller.Token);
        await CameraBench.ReachedAsync(held);

        await caller.CancelAsync();
        held.Release();

        Assert.That(await CameraBench.OutcomeOfAsync(photo), Is.InstanceOf<OperationCanceledException>());
        await AssertSlowedAsync(bench);
    }

    /// <summary>
    /// After a photo that said 40, one fails, or is given up before its program began. No photo came, so none came
    /// without a number: the camera says how it failed, or that it is well.
    /// </summary>
    [Test]
    public async Task APhotoThatNeverCame_IsNoLostNumber([Values] bool isCalledOff)
    {
        var bench = await FeedBench.RestingAsync();
        await SlowedPhotos.AssertTakenAsync(bench, "the photo that says 40");
        using var caller = new CancellationTokenSource();
        var held = bench.Stills.Hold();
        var photo = bench.Driver.CaptureAsync(PictureRequest.Usual, caller.Token);
        await CameraBench.ReachedAsync(held);

        if (isCalledOff)
            await caller.CancelAsync();
        else
            held.Fail(CameraCause.ExitFailed);
        var heard = await CameraBench.OutcomeOfAsync(photo);

        Assert.That(heard, isCalledOff
            ? Is.InstanceOf<OperationCanceledException>()
            : CameraBench.FailedAsTheModule(PartReason.HardwareFault));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(isCalledOff
            ? PartHealth.Ok(DevicePart.CameraModule)
            : new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.HardwareFault)));
    }

    /// <summary>
    /// Sees a camera whose last photo came just now without a number say so, refuse one 9 seconds after it and take it
    /// at 10.
    /// </summary>
    private static async Task AssertSlowedAsync(FeedBench bench)
    {
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.HeatUnread)));
        bench.Clock.Advance(SlowedPhotos.Rest - SlowedPhotos.Second);
        await SlowedPhotos.AssertRefusedAsync(bench, secondsLeft: 1);

        bench.Clock.Advance(SlowedPhotos.Second);
        await SlowedPhotos.AssertTakenAsync(bench, "the photo at 10 s");
    }

    /// <summary>A camera whose photo said 40 and whose next one, a second later and just now, said only this.</summary>
    private static async Task<FeedBench> AfterALostNumberAsync(double? said)
    {
        var bench = await FeedBench.RestingAsync();
        await SlowedPhotos.AssertTakenAsync(bench, "the photo that says 40");
        bench.Stills.SetSensorCelsius(said);
        bench.Clock.Advance(SlowedPhotos.Second);
        await SlowedPhotos.AssertTakenAsync(bench, "the photo that doesn't say");
        return bench;
    }
}
