using System.Collections.Concurrent;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Service.Tests.Camera;

/// <summary>
/// The pretend camera, its head healthy, but able to turn only as far as the test says, and keeping every aim it was
/// asked for, one it refused too.
/// </summary>
internal sealed class CameraWithReach(AimReach reach) : ICamera
{
    /// <summary>The reach of a head with no motor: home and nowhere else, on both axes.</summary>
    public static readonly AimReach HomeAlone = new(new AngleRange(0, 0), new AngleRange(0, 0));

    private readonly PretendCamera _camera = new();
    private readonly ConcurrentQueue<AimAngles> _aimsAsked = new();

    /// <summary>Every aim the camera was asked for, in order.</summary>
    public IReadOnlyList<AimAngles> AimsAsked => [.. _aimsAsked];

    /// <summary>How lit the scene is, unknown until a test says.</summary>
    public SceneLight Scene
    {
        get => _camera.Scene;
        set => _camera.Scene = value;
    }

    /// <inheritdoc />
    public AimAngles Aim => _camera.Aim;

    /// <inheritdoc />
    public AimReach Reach => reach;

    /// <inheritdoc />
    public PictureLimits Limits => _camera.Limits;

    /// <summary>No: it has no module to keep open.</summary>
    public bool MayKeepItsModuleOpen => false;

    /// <summary>Aims at once within the reach given, and refuses past it as a driver does.</summary>
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken)
    {
        _aimsAsked.Enqueue(aim);
        return reach.Allows(aim)
            ? _camera.AimAtAsync(aim, cancellationToken)
            : Task.FromException(new ArgumentOutOfRangeException(nameof(aim), aim, null));
    }

    /// <inheritdoc />
    public Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken) =>
        _camera.CaptureAsync(request, cancellationToken);

    /// <inheritdoc />
    public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken) =>
        _camera.ReadSceneLightAsync(cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _camera.CheckHealthAsync(cancellationToken);
}
