using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Emulators.Tests.Camera.Rigs;

/// <summary>
/// The pretend camera without motors, with its own night pictures in a lit scene and on the real clock. It has no head
/// that could turn, fail or lose where it is, so it is never a mount's rig.
/// </summary>
public sealed class FixedPretendCameraRig : ICameraFaultRig, ICameraFramingRig
{
    private readonly PretendCamera _camera = PretendCamera.WithoutMotors();

    /// <summary>A pretend camera without motors, its module ok.</summary>
    public FixedPretendCameraRig() => _camera.Scene = JudgedScene;

    /// <inheritdoc />
    public ICamera Camera => _camera;

    /// <summary>The clock the camera was made with.</summary>
    public TimeProvider Clock => _camera.Clock;

    /// <inheritdoc />
    public SceneLight JudgedScene => SceneLight.Light;

    /// <summary>Its module alone.</summary>
    public IReadOnlyList<DevicePart> Parts => ICamera.FixedParts;

    /// <summary>What the camera itself was asked for, since it has no hardware beneath it.</summary>
    public IReadOnlyList<PictureRequest> Asked => _camera.Requests;

    /// <summary>The module stops answering.</summary>
    public void FailModule() =>
        _camera.Answer(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse));

    /// <inheritdoc />
    public void EndSearches(FocusResult result, double? lensDioptres) =>
        _camera.Lens.EndSearches(result, lensDioptres);

    /// <inheritdoc />
    public void SetFocusScore(int? score) => _camera.Lens.SetFocusScore(score);

    /// <inheritdoc />
    public void SetLight(LightReading light) => _camera.Sensor.SetLight(light);

    /// <inheritdoc />
    public void SayNothingOfFraming() => _camera.Sensor.SayNothingOfFraming();

    /// <summary>The pretend camera runs nothing, so there is nothing to let go.</summary>
    public ValueTask DisposeAsync() => default;
}
