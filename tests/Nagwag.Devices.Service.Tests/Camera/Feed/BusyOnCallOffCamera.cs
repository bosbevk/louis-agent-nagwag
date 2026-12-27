using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Tests.Camera.Feed;

/// <summary>
/// A camera that holds a picture until it is called off, and then says it was busy, or that this was too soon, as one
/// whose answer comes just too late would.
/// </summary>
internal sealed class BusyOnCallOffCamera(bool saysTooSoon) : ICamera
{
    private readonly TaskCompletionSource _capturing = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Done once a picture was asked for and is held.</summary>
    public Task Capturing => _capturing.Task;

    /// <summary>It never turns.</summary>
    public AimAngles Aim => AimAngles.Home;

    /// <inheritdoc />
    public AimReach Reach { get; } = new(new AngleRange(-35, 35), new AngleRange(-35, 35));

    /// <inheritdoc />
    public PictureLimits Limits => PictureLimits.Provisional;

    /// <inheritdoc />
    public async Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        var calledOff = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var heard = cancellationToken.Register(() => calledOff.TrySetResult());
        _capturing.TrySetResult();

        await calledOff.Task;
        throw saysTooSoon
            ? CameraHeldBackException.CreateTooSoon(TimeSpan.FromSeconds(4))
            : new CameraBusyException();
    }

    /// <summary>It is only ever asked for pictures.</summary>
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken) =>
        Task.FromException(new NotSupportedException());

    /// <summary>It judges no scene.</summary>
    public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken) =>
        Task.FromException<SceneLight>(new NotSupportedException());

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartHealth>>(
            [PartHealth.Ok(DevicePart.CameraModule), PartHealth.Ok(DevicePart.HeadPosition)]);
}
