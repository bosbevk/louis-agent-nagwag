using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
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

    /// <summary>What a picture may be asked for with here.</summary>
    PictureLimits Limits { get; }

    /// <summary>
    /// Whether it may keep a real camera module open between photos. The answer never changes, and a camera that
    /// doesn't say counts as one that may.
    /// </summary>
    bool MayKeepItsModuleOpen => true;

    /// <summary>
    /// Takes one picture as it is asked for, while the caller waits, and completes only once it is taken. The camera
    /// itself refuses a request outside its limits, and throws a <see cref="CameraBusyException"/> while it can't take
    /// one, or a <see cref="CameraHeldBackException"/> with the time left while it takes fewer; it takes none then and
    /// stays well.
    /// </summary>
    Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Judges how lit the scene is from one frame, while the caller waits, and answers <see cref="SceneLight.Unknown"/>
    /// for a frame it can't judge. A camera that can't judge light takes no picture and answers the same; one already
    /// known to be down fails, as a capture does.
    /// </summary>
    Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken);
}
