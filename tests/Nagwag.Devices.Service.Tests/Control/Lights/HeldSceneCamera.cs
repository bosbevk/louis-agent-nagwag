using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Service.Tests.Control.Lights;

/// <summary>
/// The pretend camera, but its scene read hangs, deaf to its token as stuck hardware would be, until the test answers
/// it with a light, a failure or a cancellation; every read after that answers the same at once.
/// </summary>
internal sealed class HeldSceneCamera : ICamera
{
    private readonly PretendCamera _camera = new();
    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<SceneLight> _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _reads;

    /// <summary>Done once a scene read has reached the camera.</summary>
    public Task Reached => _reached.Task;

    /// <summary>How many scene reads reached the camera.</summary>
    public int Reads => Volatile.Read(ref _reads);

    /// <inheritdoc />
    public AimAngles Aim => _camera.Aim;

    /// <inheritdoc />
    public AimReach Reach => _camera.Reach;

    /// <inheritdoc />
    public PictureLimits Limits => _camera.Limits;

    /// <summary>Answers the held read, and every read after, with this light.</summary>
    public void Answer(SceneLight light) => _answer.TrySetResult(light);

    /// <summary>Fails the held read, and every read after, with this.</summary>
    public void Fail(Exception failure) => _answer.TrySetException(failure);

    /// <summary>Ends the held read, and every read after, as cancelled.</summary>
    public void Cancel() => _answer.TrySetCanceled();

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _camera.CheckHealthAsync(cancellationToken);

    /// <inheritdoc />
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken) =>
        _camera.AimAtAsync(aim, cancellationToken);

    /// <inheritdoc />
    public Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken) =>
        _camera.CaptureAsync(request, cancellationToken);

    /// <summary>Waits for the test's answer, whatever its token says.</summary>
    public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _reads);
        _reached.TrySetResult();
        return _answer.Task;
    }
}
