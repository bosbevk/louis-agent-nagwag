using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Service.Tests.Health.Fakes;

/// <summary>
/// The pretend camera, whose health check a test can make throw while it still turns and takes pictures, as a camera
/// whose driver can't read its own state would.
/// </summary>
internal sealed class UncheckableCamera : ICamera
{
    private readonly PretendCamera _camera = new();

    /// <summary>The driver that answers for the camera's two parts, which the test makes fail.</summary>
    public FailingHealthDriver Health { get; } = new(DevicePart.CameraModule, DevicePart.HeadPosition);

    /// <inheritdoc />
    public AimAngles Aim => _camera.Aim;

    /// <inheritdoc />
    public AimReach Reach => _camera.Reach;

    /// <inheritdoc />
    public PictureLimits Limits => _camera.Limits;

    /// <summary>No: it has no module to keep open.</summary>
    public bool MayKeepItsModuleOpen => false;

    /// <summary>Answers as the test's driver does.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Health.CheckHealthAsync(cancellationToken);

    /// <inheritdoc />
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken) =>
        _camera.AimAtAsync(aim, cancellationToken);

    /// <inheritdoc />
    public Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken) =>
        _camera.CaptureAsync(request, cancellationToken);

    /// <inheritdoc />
    public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken) =>
        _camera.ReadSceneLightAsync(cancellationToken);
}
