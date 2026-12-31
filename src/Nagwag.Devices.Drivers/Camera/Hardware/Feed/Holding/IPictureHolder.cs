using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Feed.Holding;

/// <summary>
/// Whoever a camera is held open for. Both calls come while the camera's lock is held, so neither may wait or ask the
/// camera anything.
/// </summary>
internal interface IPictureHolder
{
    /// <summary>Takes the next picture, in the order they were taken.</summary>
    void Take(CameraStill still);

    /// <summary>
    /// Hears, once and after the last picture, that the camera's program is gone or can't be ended: with the failure it
    /// ended on, if any, and with what its heat said when that closed it.
    /// </summary>
    void HearTheEnd(CaptureFailedException? failure, PartReason? heat);
}
