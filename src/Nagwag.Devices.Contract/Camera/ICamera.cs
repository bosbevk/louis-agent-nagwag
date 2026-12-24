using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Camera;

/// <summary>
/// A camera on a two-axis mount that takes pictures: the pretend one, and later the real one's driver. It aims as
/// <see cref="IAimMount"/> says, and takes one picture when asked.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface ICamera : IAimMount
{
    /// <summary>The parts a camera answers for, its module and its head's position, in that order.</summary>
    static IReadOnlyList<DevicePart> Parts { get; } = [DevicePart.CameraModule, DevicePart.HeadPosition];

    /// <summary>
    /// Takes one picture as it is asked for, while the caller waits. It completes only once the picture is taken, as an
    /// aim completes only once the motor has stopped.
    /// </summary>
    Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Judges how lit the scene is from one frame, while the caller waits. A frame it can't judge answers
    /// <see cref="SceneLight.Unknown"/>, never an exception; only a module that can't give a frame fails, as a
    /// capture does.
    /// </summary>
    Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken);
}
