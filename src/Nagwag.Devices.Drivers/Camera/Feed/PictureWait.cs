using Nagwag.Devices.Drivers.Camera.Feed.State;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed.Holding;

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

    // The longest wait of a caller who joined the opening, from the moment the camera opened.
    private readonly TaskCompletionSource<Task> _onceOpen = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>What its caller waits for.</summary>
    public WaitPurpose Purpose => purpose;

    /// <summary>Who the camera is opened for and is given every picture then, or none when nobody is.</summary>
    public IPictureHolder? Holder { get; init; }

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
    /// Whether its caller takes a picture in this light. A proof asks only whether the camera works, so it takes any.
    /// </summary>
    public bool Takes(PictureFit fit) => purpose switch
    {
        WaitPurpose.Proof => true,
        WaitPurpose.Opening => fit is not PictureFit.NearlyBlack,
        _ => fit is PictureFit.Good
    };

    /// <summary>
    /// Waits until its still is there, its caller leaves or it has waited its longest, and answers whether it was the
    /// last of these.
    /// </summary>
    public async Task<bool> IsOverdueAsync(CancellationToken cancellationToken)
    {
        // Whoever waits for the camera to open has the opening's own limit until it does.
        Task ending = MayOpen && !FoundOpen
            ? Task.WhenAny(Still, _onceOpen.Task.Unwrap()).WaitAsync(cancellationToken)
            : Still.WaitAsync(limits.LongestWait, clock, cancellationToken);
        await ending.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        return !Still.IsCompleted && !cancellationToken.IsCancellationRequested;
    }

    /// <summary>
    /// Starts the longest wait of a caller who joined the opening, as the camera opens without a picture for it.
    /// </summary>
    public void BeginLongestWait()
    {
        // Started here and not by its caller, who may only run on later. Nobody stops it: it is over soon enough.
        _onceOpen.TrySetResult(Task.Delay(limits.LongestWait, clock));
    }

    /// <summary>Ends the wait with its still.</summary>
    public void Give(CameraStill still) => _still.TrySetResult(still);

    /// <summary>
    /// Ends the wait with why no picture came, or with no answer when the camera was closed on purpose. That is never a
    /// cancellation, since only its caller can call it off.
    /// </summary>
    public void End(Exception? why)
    {
        if (why is null)
        {
            _still.TrySetResult(null);
            return;
        }

        // Its caller may be leaving just now and never look, so the failure is looked at here.
        _still.TrySetException(why);
        _ = _still.Task.Exception;
    }
}
