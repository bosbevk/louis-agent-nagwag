using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Drivers.Camera.Feed;

/// <summary>
/// One caller waiting for a picture from the open camera, from the moment it asked, on the device's steady count.
/// </summary>
internal sealed class PictureWait(WaitPurpose purpose, long asked, FeedLimits limits, TimeProvider clock)
{
    // Its caller runs on elsewhere, never inside the camera's lock, where this wait is ended.
    private readonly TaskCompletionSource<CameraStill?> _still =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>What its caller waits for.</summary>
    public WaitPurpose Purpose => purpose;

    /// <summary>Whether its caller may open the camera.</summary>
    public bool MayOpen => purpose is WaitPurpose.Proof or WaitPurpose.Opening;

    /// <summary>
    /// The still it was given, or why it never will be. None means the camera was closed on purpose, so its caller
    /// asks again.
    /// </summary>
    public Task<CameraStill?> Still => _still.Task;

    /// <summary>
    /// Whether this picture is one this caller may have: taken a whole exposure after it asked, or the light in it may
    /// be from before.
    /// </summary>
    public bool Counts(FeedPicture picture) =>
        clock.GetElapsedTime(asked, picture.SensorTimestamp) >= limits.LongestExposure;

    /// <summary>Ends the wait with its still.</summary>
    public void Give(CameraStill still) => _still.TrySetResult(still);

    /// <summary>
    /// Ends the wait with the failure the camera met, or with no answer when it was closed on purpose. That is never a
    /// cancellation, since only its caller can call it off.
    /// </summary>
    public void End(CaptureFailedException? why)
    {
        if (why is null) _still.TrySetResult(null);
        else _still.TrySetException(why);
    }
}
