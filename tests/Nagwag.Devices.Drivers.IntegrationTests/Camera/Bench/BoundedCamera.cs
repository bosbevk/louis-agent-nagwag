using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench;

/// <summary>
/// The camera as a bench check gets it: the driver, with a deadline on everything that is asked of it. A driver that
/// hangs lets its check go there, and its bound knows that the call still runs.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class BoundedCamera(
    ICamera driver, BenchBound bound, TimeSpan captureDeadline, TimeSpan aimDeadline, TimeSpan checkDeadline) : ICamera
{
    /// <summary>Where the driver says its head is. Whoever asks waits for it on their own thread.</summary>
    public AimAngles Aim => AskOnThisThread(() => driver.Aim, nameof(Aim));

    /// <summary>How far the driver says its head can turn, waited for in the same way.</summary>
    public AimReach Reach => AskOnThisThread(() => driver.Reach, nameof(Reach));

    /// <summary>What the driver says a picture may be asked for with, waited for in the same way.</summary>
    public PictureLimits Limits => AskOnThisThread(() => driver.Limits, nameof(Limits));

    /// <summary>Whether the driver says it may keep its module open, waited for in the same way.</summary>
    public bool MayKeepItsModuleOpen =>
        AskOnThisThread(() => driver.MayKeepItsModuleOpen, nameof(MayKeepItsModuleOpen));

    /// <inheritdoc />
    public Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken) =>
        bound.RunAsync(token => driver.CaptureAsync(request, token), captureDeadline, cancellationToken,
            nameof(CaptureAsync));

    /// <inheritdoc />
    public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken) =>
        bound.RunAsync(driver.ReadSceneLightAsync, captureDeadline, cancellationToken, nameof(ReadSceneLightAsync));

    /// <inheritdoc />
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken) =>
        bound.RunAsync(token => driver.AimAtAsync(aim, token), aimDeadline, cancellationToken, nameof(AimAtAsync));

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        bound.RunAsync(driver.CheckHealthAsync, checkDeadline, cancellationToken, nameof(CheckHealthAsync));

    /// <summary>What the driver says about itself at once, or a failure at the time an aim would get.</summary>
    private T AskOnThisThread<T>(Func<T> ask, string name) =>
        bound.RunAsync(_ => Task.FromResult(ask()), aimDeadline, CancellationToken.None, name)
            .GetAwaiter().GetResult();
}
