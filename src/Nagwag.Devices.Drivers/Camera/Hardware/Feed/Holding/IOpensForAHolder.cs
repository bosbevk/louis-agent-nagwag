namespace Nagwag.Devices.Drivers.Camera.Hardware.Feed.Holding;

/// <summary>
/// A camera module that can be opened for one holder, who is given every picture from the first on, and closed again
/// for that holder alone.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal interface IOpensForAHolder
{
    /// <summary>
    /// Opens the camera to stay open and gives its first good picture, which the holder is given too. Called off before
    /// that picture, it leaves nothing open and the holder hears nothing.
    /// </summary>
    Task<CameraStill> OpenAsync(IPictureHolder holder, CancellationToken cancellationToken);

    /// <summary>
    /// Closes the camera if it is this holder's, and comes back only once its program is gone, or throws a
    /// <see cref="CaptureFailedException"/> when it couldn't be ended.
    /// </summary>
    Task CloseAsync(IPictureHolder holder);
}
