using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Emulators.Tests.Camera.Rigs;

/// <summary>
/// The pretend camera with its own night pictures, in a lit scene, on a clock that never moves, with its module and
/// its head failed through the health a test sets.
/// </summary>
public sealed class PretendCameraRig : ICameraFaultRig, ICameraFramingRig, IAimMountRig
{
    /// <summary>When every picture is taken, on the rig's clock.</summary>
    private static readonly DateTimeOffset Taken = new(2026, 12, 6, 22, 15, 0, TimeSpan.Zero);

    private readonly PretendCamera _camera;

    /// <summary>A pretend camera facing home, every part ok.</summary>
    public PretendCameraRig()
    {
        Clock = new FixedClock(Taken);
        _camera = new PretendCamera
        {
            Clock = Clock,
            Scene = JudgedScene
        };
    }

    /// <inheritdoc />
    public ICamera Camera => _camera;

    /// <inheritdoc />
    public IAimMount Mount => _camera;

    /// <summary>The pretend camera always starts at home.</summary>
    public AimAngles Resting => AimAngles.Home;

    /// <inheritdoc />
    public TimeProvider Clock { get; }

    /// <inheritdoc />
    public SceneLight JudgedScene => SceneLight.Light;

    /// <summary>The module stops answering.</summary>
    public void FailModule() =>
        _camera.Answer(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse));

    /// <summary>What the camera itself was asked for, since it has no hardware beneath it.</summary>
    public IReadOnlyList<PictureRequest> Asked => _camera.Requests;

    /// <inheritdoc />
    public void EndSearches(FocusResult result, double? lensDioptres) =>
        _camera.Lens.EndSearches(result, lensDioptres);

    /// <inheritdoc />
    public void SetFocusScore(int? score) => _camera.Lens.SetFocusScore(score);

    /// <inheritdoc />
    public void SetLight(LightReading light) => _camera.Sensor.SetLight(light);

    /// <inheritdoc />
    public void SayNothingOfFraming() => _camera.Sensor.SayNothingOfFraming();

    /// <summary>The head has a hardware fault.</summary>
    public void FailHead() =>
        _camera.Answer(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault));

    /// <summary>The head no longer knows where it is.</summary>
    public void LoseHeadPosition() =>
        _camera.Answer(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.PositionLost));

    /// <summary>The pretend camera runs nothing, so there is nothing to let go.</summary>
    public ValueTask DisposeAsync() => default;
}
