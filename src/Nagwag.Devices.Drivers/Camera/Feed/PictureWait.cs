using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Drivers.Camera.Feed;

/// <summary>
/// One caller waiting for a picture from the open camera, from the moment it asked, on the device's steady count, with
/// whether it found the camera open then.
/// </summary>
internal sealed class PictureWait(WaitPurpose purpose, bool foundOpen, long asked, FeedLimits limits,
    TimeProvider clock)
{
    // Its caller runs on elsewhere, never inside the camera's lock, where this wait is ended.
    private readonly TaskCompletionSource<CameraStill?> _still =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>What its caller waits for.</summary>
    public WaitPurpose Purpose => purpose;

    /// <summary>Whether its caller may open the camera.</summary>
    public bool MayOpen => purpose is WaitPurpose.Proof or WaitPurpose.Opening;

    /// <summary>
    /// Whether the camera was open when its caller asked. One that opened since owed that caller nothing yet.
    /// </summary>
    public bool FoundOpen => foundOpen;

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

    /// <summary>
    /// Waits until its still is there, its caller leaves or it has waited its longest, and answers whether it was the
    /// last of these.
    /// </summary>
    public async Task<bool> IsOverdueAsync(CancellationToken cancellationToken)
    {
        // Whoever waits for the camera to open has the opening's own limit instead.
        var longest = MayOpen && !FoundOpen ? Timeout.InfiniteTimeSpan : limits.LongestWait;
        Task still = Still.WaitAsync(longest, clock, cancellationToken);
        await still.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        return !Still.IsCompleted && !cancellationToken.IsCancellationRequested;
    }

    /// <summary>Ends the wait with its still.</summary>
    public void Give(CameraStill still) => _still.TrySetResult(still);

    /// <summary>
    /// Ends the wait with why no picture came, or with no answer when the camera was closed on purpose. That is never a
    /// cancellation, since only its caller can call it off.
    /// </summary>
    public void End(Exception? why)
    {
        if (why is null) _still.TrySetResult(null);
        else _still.TrySetException(why);
    }
}
