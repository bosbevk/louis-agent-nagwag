namespace Nagwag.Devices.Drivers.Camera.Hardware.Feed;

/// <summary>
/// One open camera, giving one picture after another until it fails or is closed. Disposing it never throws, fails a
/// read still waiting, may be asked more than once, and comes back once its program is gone or its own time to end it
/// is over.
/// </summary>
public interface ICameraFeed : IAsyncDisposable
{
    /// <summary>
    /// Gives the next picture, waiting as long as none comes; called off, only the wait ends, by a
    /// <see cref="FeedCalledOffException"/>. A picture too big or broken, or a program that died, throws a
    /// <see cref="CaptureFailedException"/> naming it, now and at every read after.
    /// </summary>
    Task<FeedPicture> ReadAsync(CancellationToken cancellationToken);
}
