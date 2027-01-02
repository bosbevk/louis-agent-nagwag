using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Contract.Camera.Open;

/// <summary>
/// One hold on an open camera, from its first picture until its end. Its owner says again and again that it still
/// wants it, reads the pictures and lets it go; a hold that has ended never touches a later one.
/// </summary>
public interface IOpenCamera
{
    /// <summary>
    /// Done once the camera is closed and its program is gone, or is known not to go, with why. It never fails.
    /// </summary>
    Task<OpenCameraEnd> Ended { get; }

    /// <summary>
    /// Says that the owner still wants it until this moment of the camera's own clock, and answers whether it is still
    /// held. The camera closes by itself at that moment, or after <see cref="OpenCameraLimits.LongestWithoutAWord"/>
    /// without this, whichever comes first.
    /// </summary>
    bool HoldOn(SteadyMoment until);

    /// <summary>
    /// Gives one picture after another as they come, the one that opened the camera first, each with the moment it was
    /// taken, until the hold ends. Whoever reads too slowly misses the oldest and never holds the camera up.
    /// </summary>
    IAsyncEnumerable<CameraFrame> ReadPicturesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Lets the camera go for this reason, and comes back once its program is gone, with why it really ended. One that
    /// won't go in <see cref="OpenCameraLimits.LongestClosing"/> fails as the camera module.
    /// </summary>
    Task<OpenCameraEnd> LetGoAsync(LetGoWhy why);
}
