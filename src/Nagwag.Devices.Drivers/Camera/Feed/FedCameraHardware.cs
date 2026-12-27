using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Drivers.Camera.Feed;

/// <summary>
/// The camera module kept open: one program gives pictures from its opening until it fails or is closed, and each
/// caller gets the first one taken after its call. Only a proof or an opening opens it, and it can give only the usual
/// picture.
/// </summary>
/// <remarks>
/// Adapter: it answers as a camera that takes single stills does, so the driver's health, its wait after a failure and
/// its notes hold for an open camera without a second driver.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class FedCameraHardware(ICameraFeedPort port, FeedLimits limits, TimeProvider clock) : ICameraHardware
{
    private readonly Lock _gate = new();
    private readonly FeedReader _reader = new(port, clock);
    private FeedRun? _run;
    private CameraLoss? _lost;

    /// <inheritdoc />
    public bool HoldsAChild => port.HoldsAChild;

    /// <summary>Why and when the camera was lost, until a new opening gives its first good picture.</summary>
    public CameraLoss? Lost
    {
        get
        {
            lock (_gate)
                return _lost;
        }
    }

    /// <summary>
    /// Gives the first picture taken after this call, opening the camera for it if need be, and closes the camera again
    /// unless somebody keeps it open. It comes back only once that program is gone, and fails if it won't go.
    /// </summary>
    public async Task<CameraStill> ProveAsync(CancellationToken cancellationToken)
    {
        var (run, still) = await JoinUntilGivenAsync(WaitPurpose.Proof, cancellationToken);
        if (CloseUnlessHeld(run))
        {
            await run.CallOffAsync();
            if (await run.Ended is { } failure) throw failure;
        }

        // The picture of a caller who left meanwhile goes to nobody, and a failure was told before this.
        cancellationToken.ThrowIfCancellationRequested();
        return still;
    }

    /// <summary>
    /// Opens the camera to stay open and gives its first good picture, or the next one when it is open already. Called
    /// off before that picture, it leaves open only what somebody else opened.
    /// </summary>
    public async Task<CameraStill> OpenAsync(CancellationToken cancellationToken)
    {
        var (_, still) = await JoinUntilGivenAsync(WaitPurpose.Opening, cancellationToken);
        return still;
    }

    /// <summary>
    /// Gives the first picture taken after this call. It refuses any but the usual one, and over a closed camera it
    /// throws why it was lost and opens nothing.
    /// </summary>
    public async Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // The program took its settings when it started, so a picture with its own is the caller's mistake and no
        // failure of the module.
        if (request != PictureRequest.Usual) throw new ArgumentOutOfRangeException(nameof(request));

        var (_, still) = await JoinUntilGivenAsync(WaitPurpose.Picture, cancellationToken);

        // It may have come just as its caller left, and then it goes to nobody.
        cancellationToken.ThrowIfCancellationRequested();
        return still;
    }

    /// <inheritdoc />
    public async Task CloseAsync()
    {
        if (TakeRunToClose() is not { } run)
        {
            // Nothing is open, but an earlier program may still be there.
            if (HoldsAChild) throw new CaptureFailedException(CameraCause.Unreapable);
            return;
        }

        // Whatever else it ended on, its program is gone.
        await run.CallOffAsync();
        if (await run.Ended is { Cause: CameraCause.Unreapable } failure) throw failure;
    }

    /// <summary>
    /// Waits on the camera until it gives this caller a picture, asking again each time the camera is closed on purpose
    /// under it, and says which run gave it.
    /// </summary>
    private async Task<(FeedRun Run, CameraStill Still)> JoinUntilGivenAsync(WaitPurpose purpose,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (run, wait) = Enter(purpose);

            // One that is being closed on purpose gives nothing more, so the caller only waits until it is out of the
            // way.
            if (wait is null) await run.Ended.WaitAsync(cancellationToken);
            else if (await WaitAsync(run, wait, cancellationToken) is { } still) return (run, still);
        }
    }

    /// <summary>
    /// Lets a caller wait on the camera there is, or opens one for it if it may, or throws why there is none. No wait
    /// means that the camera is being closed on purpose and is in the way.
    /// </summary>
    private (FeedRun Run, PictureWait? Wait) Enter(WaitPurpose purpose)
    {
        lock (_gate)
        {
            if (_run is { IsClosing: true } closing) return (closing, null);

            var wait = new PictureWait(purpose, clock.GetTimestamp(), limits, clock);
            if (_run is { } open)
            {
                open.Join(wait);
                return (open, wait);
            }

            // A camera that isn't open and wasn't lost is no failure of the module.
            if (!wait.MayOpen) throw _lost?.Failure ?? (Exception)new InvalidOperationException();

            _run = new FeedRun(wait);
            Start(_run);
            return (_run, wait);
        }
    }

    /// <summary>
    /// Waits for this caller's picture, or gives none when the camera was closed on purpose. One that gives up ends
    /// only its own wait, or the opening too when nobody else waits who may open, and then hears so once its program
    /// is gone.
    /// </summary>
    private async Task<CameraStill?> WaitAsync(FeedRun run, PictureWait wait, CancellationToken cancellationToken)
    {
        // Whoever comes first ends this, and the lock says who that was, so a picture and a call-off never both win.
        Task still = wait.Still.WaitAsync(cancellationToken);
        await still.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (wait.Still.IsCompleted) return await wait.Still;

        if (GiveUp(run, wait))
        {
            await run.CallOffAsync();
            if (await run.Ended is { } failure) throw failure;
        }

        // Its picture may have come just before it gave up. It is then given, since the camera is open on it, and an
        // opening must hear that.
        if (wait.Still.IsCompleted) return await wait.Still;
        throw new OperationCanceledException(cancellationToken);
    }

    /// <summary>Starts this run's reader on a thread of its own, so nothing it does runs under the lock.</summary>
    private void Start(FeedRun run) => Task.Run(async () =>
    {
        var failure = await _reader.ReadUntilItEndsAsync((picture, still) => Take(run, picture, still), run.Closing);
        End(run, failure);
    });

    /// <summary>
    /// Every good picture passes here, whether or not anyone waits, and the first one of a run clears a loss.
    /// </summary>
    private void Take(FeedRun run, FeedPicture picture, CameraStill still)
    {
        lock (_gate)
        {
            if (run.Take(picture, still)) _lost = null;
        }
    }

    /// <summary>
    /// Every run's end passes here, once its program is gone or can't be ended. An open camera that failed is a loss.
    /// </summary>
    private void End(FeedRun run, CaptureFailedException? failure)
    {
        lock (_gate)
        {
            // An opening that failed leaves an older loss as it is, since the camera was never back.
            if (failure is not null && run.IsOpen) _lost = new CameraLoss(failure, clock.GetTimestamp());
            _run = null;
            run.End(failure);
        }
    }

    /// <summary>Forgets a caller who gave up, and answers whether its opening must end.</summary>
    private bool GiveUp(FeedRun run, PictureWait wait)
    {
        lock (_gate)
            return run.GiveUp(wait);
    }

    /// <summary>Marks this run closing unless somebody keeps it open, and answers whether it did.</summary>
    private bool CloseUnlessHeld(FeedRun run)
    {
        // One step under the lock, so an opening either comes first and keeps it open, or finds it closing.
        lock (_gate)
        {
            if (run.IsHeld) return false;

            run.MarkClosing();
            return true;
        }
    }

    /// <summary>The run to close, whose pictures count for nobody from now on, if there is one.</summary>
    private FeedRun? TakeRunToClose()
    {
        lock (_gate)
        {
            _run?.MarkClosing();
            return _run;
        }
    }
}
