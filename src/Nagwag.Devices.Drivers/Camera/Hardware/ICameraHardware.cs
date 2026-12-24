using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Devices.Drivers.Camera.Hardware;

/// <summary>
/// The camera module as the driver sees it: one call that takes a still and hands back its JPEG, with the sensor's
/// time when it gave one. A capture that fails throws a <see cref="CaptureFailedException"/> naming its cause, and one
/// called off throws only once nothing is left running.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface ICameraHardware
{
    /// <summary>
    /// Whether a program that couldn't be ended may still hold the camera. It answers at once and starts nothing.
    /// </summary>
    bool HoldsAChild { get; }

    /// <summary>Takes one still as it is asked for; a missing or unreadable sensor time never fails it.</summary>
    Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken);
}
