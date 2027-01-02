using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.FastPhotos.Keeping;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes.Watching;

namespace Nagwag.Devices.Service.FastPhotos;

/// <summary>
/// The one owner in the service of an open camera. It opens the camera for a watch, says until when it is wanted, hands
/// on its photos and lets it go, and nothing it does makes the watch's loop wait.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class WatchedCamera(
    IStaysOpen camera,
    PartCalls calls,
    HeldPhotos photos,
    TimeSpan openingDeadline,
    TimeProvider clock,
    ILogger<WatchedCamera> logger)
{
    /// <summary>The part an opening asks.</summary>
    private static readonly DevicePart[] Module = [DevicePart.CameraModule];

    private readonly Lock _gate = new();
    private Hold? _hold;
    private SteadyMoment _notBefore;
    private GapReason _whyNone = GapReason.CameraClosed;

    // Whether openings break for a reason nobody else tells, so a streak of them is told once.
    private bool _isBreaking;

    /// <summary>How long the camera is left alone after an opening that failed.</summary>
    public static TimeSpan RestAfterAFailure { get; } = TimeSpan.FromSeconds(10);

    /// <summary>Why the camera gives no photos now, or none while it is open.</summary>
    public GapReason? WhyNone
    {
        get
        {
            lock (_gate)
            {
                return _hold switch
                {
                    { IsLetGo: true } => GapReason.CameraClosed,
                    { Camera: not null } => null,
                    { } => GapReason.CameraOpening,
                    null => _whyNone
                };
            }
        }
    }

    /// <summary>
    /// Says that a watch wants the camera until this moment: an open one hears it, and a closed one begins to open once
    /// it may.
    /// </summary>
    public void Keep(SteadyMoment until)
    {
        IOpenCamera? open;
        lock (_gate)
        {
            if (_hold is null)
            {
                Begin(until);
                return;
            }

            // One that was let go never hears of it again, so even if it missed that, it closes by itself.
            if (_hold.IsLetGo) return;

            open = _hold.Camera;
            if (open is null) _hold.OpenUntil(until);
        }

        open?.HoldOn(until);
    }

    /// <summary>
    /// Lets the camera go for this reason, open or still opening. With none in hand it does nothing.
    /// </summary>
    public void LetGo(LetGoWhy why)
    {
        Hold hold;
        lock (_gate)
        {
            if (_hold is not { IsLetGo: false }) return;

            hold = _hold;
            hold.Why = why;
        }

        // Elsewhere, so a camera that is slow to hear of it never holds up the loop.
        _ = hold.Camera is { } open ? Task.Run(() => CloseAsync(open, why)) : hold.CalledOff.CancelAsync();
    }

    /// <summary>Begins to open the camera, unless it is left alone for a while yet. The gate is held.</summary>
    private void Begin(SteadyMoment until)
    {
        if (_notBefore.FindTimeLeft(clock) > TimeSpan.Zero) return;

        var hold = _hold = new Hold(clock);
        hold.OpenUntil(until);
        _ = Task.Run(() => RunAsync(hold));
    }

    /// <summary>
    /// One hold from its opening to its end, which always leaves the camera free to be opened again. It never throws.
    /// </summary>
    private async Task RunAsync(Hold hold)
    {
        (GapReason Why, TimeSpan Pause) ended;
        try
        {
            ended = (await HoldAsync(hold), TimeSpan.Zero);
            _isBreaking = false;
        }
        catch (Exception failure)
        {
            ended = Judge(failure, hold.CalledOff.IsCancellationRequested);
        }

        Free(ended.Why, ended.Pause);
    }

    /// <summary>Leaves the camera free to be opened again after this pause, and keeps why it gives no photos.</summary>
    private void Free(GapReason why, TimeSpan pause)
    {
        lock (_gate)
        {
            _hold = null;
            _whyNone = why;
            _notBefore = SteadyMoment.After(pause, clock);
        }
    }

    /// <summary>
    /// Opens the camera, hands on every photo until the hold ends, and says why there are none after it.
    /// </summary>
    private async Task<GapReason> HoldAsync(Hold hold)
    {
        // The camera itself knows only the opening's deadline. What ends an opening sooner is the watch, which the hold
        // calls it off by, so a watch that is asked for meanwhile keeps it going.
        var atTheLatest = SteadyMoment.After(openingDeadline, clock);
        var open = await calls.RunAsync(Module, token => camera.OpenAsync(atTheLatest, token), openingDeadline,
            CallerRelease.WhenTheCallEnds, hold.CalledOff.Token);

        // Let go in the very moment it opened: nobody else has it in hand, so it is closed here.
        if (TakeInHand(hold, open) is { } why)
        {
            await CloseAsync(open, why);
            return GapReason.CameraClosed;
        }

        // From here on it closes by itself when the watch ends, at once if that has been.
        open.HoldOn(hold.Until);

        try
        {
            await foreach (var photo in open.ReadPicturesAsync(CancellationToken.None)) photos.Keep(photo);
        }
        catch (Exception)
        {
            // A camera whose photos nobody keeps isn't left open.
            await CloseAsync(open, LetGoWhy.Asked);
            throw;
        }

        return WhyNoneAfter(await open.Ended);
    }

    /// <summary>Keeps the opened camera in hand, or says why it was let go meanwhile.</summary>
    private LetGoWhy? TakeInHand(Hold hold, IOpenCamera open)
    {
        lock (_gate)
        {
            if (hold.Why is null) hold.Camera = open;
            return hold.Why;
        }
    }

    /// <summary>
    /// Lets an open camera go. One that won't close is marked down by its call, and nothing here can do more.
    /// </summary>
    private async Task CloseAsync(IOpenCamera open, LetGoWhy why)
    {
        try
        {
            await calls.RunAsync(Module, _ => open.LetGoAsync(why), CancellationToken.None);
        }
        catch (Exception failure)
        {
            if (failure is not PartFailedException) TellOnce(failure);
        }
    }

    /// <summary>Why there are no photos after a hold that ended like this.</summary>
    private static GapReason WhyNoneAfter(OpenCameraEnd end) => end.By switch
    {
        OpenCameraEndedBy.Heat => GapReason.Heat,
        OpenCameraEndedBy.Lost => GapReason.CameraFailed,
        _ => GapReason.CameraClosed
    };

    /// <summary>
    /// Why an opening that failed like this gives no photos, and how long the camera is left alone after it.
    /// </summary>
    private (GapReason Why, TimeSpan Pause) Judge(Exception failure, bool isCalledOff)
    {
        switch (failure)
        {
            // One that nobody called off took too long, which is a failure like any other.
            case OperationCanceledException when isCalledOff:
            case CameraBusyException:
                return (GapReason.CameraClosed, TimeSpan.Zero);
            case CameraHeldBackException { Left: { } left }:
                TellOfTheRest(left);
                return (GapReason.CameraClosed, left);
            case CameraHeldBackException:
                return (GapReason.Heat, TimeSpan.Zero);
            // Told by the call already, in the log and the health.
            case PartFailedException or DriverTimedOutException:
                return (GapReason.CameraFailed, RestAfterAFailure);
            default:
                TellOnce(failure);
                return (GapReason.CameraFailed, RestAfterAFailure);
        }
    }

    /// <summary>
    /// Writes that the camera still rests this long. That is once for each rest, since nobody asks it again before.
    /// </summary>
    private void TellOfTheRest(TimeSpan left)
    {
        var waits = new WatchWaitsForRestHoles((int)Math.Ceiling(left.TotalSeconds));
        logger.LogInformation("{Waits}", MessageText.Format(CameraMessage.WatchWaitsForRest, waits));
    }

    /// <summary>Writes one warning for a failure with no part at fault, until a hold has ended well again.</summary>
    private void TellOnce(Exception failure)
    {
        if (_isBreaking) return;

        _isBreaking = true;
        var broke = new WatchHoldBrokeHoles(DiagnosticText.From(failure));
        logger.LogWarning("{Broke}", MessageText.Format(CameraMessage.WatchHoldBroke, broke));
    }

    /// <summary>One time the camera is opened for a watch, from its beginning until it is closed again.</summary>
    private sealed class Hold(TimeProvider clock)
    {
        /// <summary>Until when the camera was wanted when it opened, by the newest word before that.</summary>
        public SteadyMoment Until { get; private set; }

        /// <summary>The camera in hand, or none while it still opens.</summary>
        public IOpenCamera? Camera { get; set; }

        /// <summary>Why it was let go, or none while it is wanted.</summary>
        public LetGoWhy? Why { get; set; }

        /// <summary>Whether it was let go.</summary>
        public bool IsLetGo => Why is not null;

        /// <summary>
        /// Calls the opening off. It may be called just as the hold ends, so nobody disposes it, and its one timer runs
        /// out by itself.
        /// </summary>
        public CancellationTokenSource CalledOff { get; } = new(Timeout.InfiniteTimeSpan, clock);

        /// <summary>Lets the opening go on until this moment, whatever was said before.</summary>
        public void OpenUntil(SteadyMoment until)
        {
            Until = until;
            var left = until.FindTimeLeft(clock);
            CalledOff.CancelAfter(left > TimeSpan.Zero ? left : TimeSpan.Zero);
        }
    }
}
