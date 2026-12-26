using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Devices.Drivers.Camera.Hardware;

/// <summary>
/// The camera module as the driver sees it: one call that takes a still and hands back its JPEG, with what the module
/// said of it. A capture that fails throws a <see cref="CaptureFailedException"/> naming its cause, called off or not,
/// and one called off gives no still and ends only once nothing is left running.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface ICameraHardware
{
    /// <summary>
    /// Whether a program that couldn't be ended may still hold the camera. It answers at once and starts nothing.
    /// </summary>
    bool HoldsAChild { get; }

    /// <summary>
    /// Takes one still as it is asked for, or refuses a request it can't follow, which is no failure of the module. A
    /// sensor time or a lens that is missing or can't be read never fails it.
    /// </summary>
    Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken);
}
