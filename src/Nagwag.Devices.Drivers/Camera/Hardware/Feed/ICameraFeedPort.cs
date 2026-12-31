namespace Nagwag.Devices.Drivers.Camera.Hardware.Feed;

/// <summary>
/// The camera module kept open, as the driver's side of it sees it: each open starts the camera's program afresh, so
/// a feed that failed is thrown away and never used again.
/// </summary>
/// <remarks>
/// Factory: whoever opened a feed owns and closes it, and asks for a new one after a failure instead of mending the
/// old one.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface ICameraFeedPort
{
    /// <summary>
    /// Whether a closed feed's program couldn't be ended and may still hold the camera. It answers at once, starts
    /// nothing, never throws, and says yes when it can't tell.
    /// </summary>
    bool HoldsAChild { get; }

    /// <summary>
    /// Ends once no other camera program is in the way, which may take a bounded while when one is just finishing, or
    /// throws a <see cref="CaptureFailedException"/> naming the one that is. It starts nothing.
    /// </summary>
    Task EnsureVacantAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Opens a new feed, which the caller owns and disposes; called off, it leaves no program, and one that waited for
    /// a picture then says so by a <see cref="FeedCalledOffException"/>. While a program that couldn't be ended is held
    /// it starts none, and throws a <see cref="CaptureFailedException"/> naming that.
    /// </summary>
    Task<ICameraFeed> OpenAsync(CancellationToken cancellationToken);
}
