using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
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
    public int Degrees => _camera.Degrees;

    /// <inheritdoc />
    public AngleRange Reach => _camera.Reach;

    /// <summary>Answers as the test's driver does.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Health.CheckHealthAsync(cancellationToken);

    /// <inheritdoc />
    public Task PanToAsync(int degrees, CancellationToken cancellationToken) =>
        _camera.PanToAsync(degrees, cancellationToken);

    /// <inheritdoc />
    public Task<CameraFrame> CaptureAsync(CancellationToken cancellationToken) =>
        _camera.CaptureAsync(cancellationToken);
}
