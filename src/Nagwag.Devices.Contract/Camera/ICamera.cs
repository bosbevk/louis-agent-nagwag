using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Camera;

/// <summary>
/// A camera that takes one picture when asked: the pretend one, and the real one's driver. One with motors aims as
/// <see cref="IAimMount"/> says, and one without says so by its reach, which is fixed.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface ICamera : IAimMount
{
    /// <summary>The parts a camera with motors answers for, its module and its head's position, in order.</summary>
    static IReadOnlyList<DevicePart> Parts { get; } = [DevicePart.CameraModule, DevicePart.HeadPosition];

    /// <summary>
    /// The parts a camera without motors answers for, its module alone. It refuses every aim, home too, with an
    /// <see cref="NotSupportedException"/>, never as a part's fault: it has no head that could fail.
    /// </summary>
    static IReadOnlyList<DevicePart> FixedParts { get; } = [DevicePart.CameraModule];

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
