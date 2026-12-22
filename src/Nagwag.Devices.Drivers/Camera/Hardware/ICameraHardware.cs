namespace Nagwag.Devices.Drivers.Camera.Hardware;

/// <summary>
/// The camera module as the driver sees it: one call that takes a still and hands back its JPEG, with the sensor's
/// time when it gave one. A capture that fails throws a <see cref="CaptureFailedException"/> naming its cause, and one
/// called off throws only once nothing is left running.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface ICameraHardware
{
    /// <summary>Takes one still; a missing or unreadable sensor time never fails it.</summary>
    Task<CameraStill> CaptureStillAsync(CancellationToken cancellationToken);
}
