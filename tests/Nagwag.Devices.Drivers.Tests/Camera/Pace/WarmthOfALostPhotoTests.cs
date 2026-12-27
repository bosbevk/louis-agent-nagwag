using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Cooling;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;

namespace Nagwag.Devices.Drivers.Tests.Camera.Pace;

/// <summary>
/// A photo that reaches nobody still says how warm the camera was, so no way of leaving takes the camera past its
/// limit.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class WarmthOfALostPhotoTests
{
    /// <summary>
    /// The caller leaves while the photo is taken, and it comes whole all the same and says 50. Its caller hears only
    /// that they left. The camera is stopped, and the next photo is refused with nothing started.
    /// </summary>
    [Test]
    public async Task APhotoWhoseCallerLeft_StillSaysHowWarmItWas([Values] DrivenCamera camera)
    {
        var bench = await FeedBench.RestingAsync(camera);
        bench.Stills.SetSensorCelsius(50);
        using var caller = new CancellationTokenSource();
        var held = bench.Stills.HoldPastItsCallOff();
        var photo = bench.Driver.CaptureAsync(PictureRequest.Usual, caller.Token);
        await CameraBench.ReachedAsync(held);

        await caller.CancelAsync();
        held.Release();
        var heard = await CameraBench.OutcomeOfAsync(photo);
        var before = bench.Started;

        Assert.That(heard, Is.InstanceOf<OperationCanceledException>());
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Overheated));
        Assert.That(await bench.OutcomeOfAPhotoAsync(), CameraBench.FailedAsTheModule(PartReason.Overheated));
        Assert.That(bench.Started, Is.EqualTo(before), "the next photo");
    }

    /// <summary>
    /// The camera had said 50 before its photo failed. Its caller hears of the failure, and the camera is stopped for
    /// its heat.
    /// </summary>
    [Test]
    public async Task AFailedPhotoThatSaid50_StopsTheCamera()
    {
        var bench = await FeedBench.RestingAsync();
        bench.Stills.Fail(CameraCause.ExitFailed, celsius: 50);

        var heard = await bench.OutcomeOfAPhotoAsync();

        Assert.That(heard, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Overheated));
    }
}
