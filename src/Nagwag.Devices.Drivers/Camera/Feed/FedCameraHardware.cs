using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Drivers.Camera.Feed;

/// <summary>
/// The camera module at rest and kept open: at rest each picture is a single still, and once a proof or an opening has
/// opened it, one program gives each caller the first usual picture taken after its call. The two never have the
/// module at once.
/// </summary>
/// <remarks>
/// Adapter: it answers as a camera that takes single stills does, so the driver's health, its wait after a failure and
/// its notes hold for an open camera without a second driver.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class FedCameraHardware(ICameraFeedPort port, ICameraHardware stills, FeedLimits limits,
    TimeProvider clock) : ICameraHardware
{
    private readonly Lock _gate = new();
    private readonly FeedReader _reader = new(port, limits, clock);

    // A run and a single still are never there together.
    private readonly StillTurn _turn = new();
    private FeedRun? _run;
    private CameraLoss? _lost;

    /// <inheritdoc />
    public bool HoldsAChild => port.HoldsAChild || stills.HoldsAChild;

    /// <inheritdoc />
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
    /// Gives a single still at rest, as it is asked for, or the open camera's next picture, which is always the usual
    /// one. It opens nothing, and never waits for a camera that is busy or was lost: it throws that instead.
    /// </summary>
    public async Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (JoinOrTakeTheRest(request) is not { } joined)
            return await TakeSingleStillAsync(request, cancellationToken);

        var still = await WaitAsync(joined.Run, joined.Wait, cancellationToken);

        // It may have come just as its caller left, and then it goes to nobody.
        cancellationToken.ThrowIfCancellationRequested();

        // None comes when the camera was closed on purpose under it.
        return still ?? throw new CameraBusyException();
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
    /// Waits on the camera until it gives this proof or opening a picture, opening it if need be and again each time it
    /// is closed on purpose under it, and says which run gave it.
    /// </summary>
    private async Task<(FeedRun Run, CameraStill Still)> JoinUntilGivenAsync(WaitPurpose purpose,
        CancellationToken cancellationToken)
    {
        // From here until it leaves no new single still goes before it.
        CountOpeners(1);
        try
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (JoinOrOpen(purpose, out var inTheWay) is not { } joined)
                    await inTheWay.WaitAsync(cancellationToken);
                else if (await WaitAsync(joined.Run, joined.Wait, cancellationToken) is { } still)
                    return (joined.Run, still);
            }
        }
        finally
        {
            CountOpeners(-1);
        }
    }

    /// <summary>
    /// Lets a proof or an opening wait on the camera there is, or opens it, or gives neither and says what must end
    /// first: a single still, or a camera being closed on purpose.
    /// </summary>
    private (FeedRun Run, PictureWait Wait)? JoinOrOpen(WaitPurpose purpose, out Task inTheWay)
    {
        lock (_gate)
        {
            var ending = _turn.StillEnded ?? (_run is { IsClosing: true } closing ? closing.Ended : null);
            inTheWay = ending ?? Task.CompletedTask;
            if (ending is not null) return null;

            if (_run is { } open) return (open, open.Join(NewWait(purpose)));

            // The feed's port refuses beside a program of its own, and knows nothing of the still's.
            if (stills.HoldsAChild) throw new CaptureFailedException(CameraCause.Unreapable);

            var wait = NewWait(purpose);
            _run = new FeedRun(wait);
            Start(_run);
            return (_run, wait);
        }
    }

    /// <summary>
    /// Lets a picture wait on the open camera, or gives nothing when the camera rests, which is then this caller's for
    /// one single still. It throws why it can do neither.
    /// </summary>
    private (FeedRun Run, PictureWait Wait)? JoinOrTakeTheRest(PictureRequest request)
    {
        lock (_gate)
        {
            if (_run is { IsClosing: false } open)
            {
                // The program took its settings when it started, so a picture with its own is the caller's mistake and
                // no failure of the module.
                if (request != PictureRequest.Usual) throw new ArgumentOutOfRangeException(nameof(request));
                return (open, open.Join(NewWait(WaitPurpose.Picture)));
            }

            // It is closing, a single still runs, or somebody waits to open it, who goes first.
            if (_run is not null || !_turn.IsFree) throw new CameraBusyException();

            // A single still would hide the loss, and may not begin beside a program that won't go.
            if (_lost is { } lost) throw lost.Failure;
            if (port.HoldsAChild) throw new CaptureFailedException(CameraCause.Unreapable);

            _turn.BeginStill();
            return null;
        }
    }

    /// <summary>A caller's wait that begins now, on the camera as it is, under the lock.</summary>
    private PictureWait NewWait(WaitPurpose purpose) =>
        new(purpose, _run is { IsOpen: true }, clock.GetTimestamp(), limits, clock);

    /// <summary>
    /// Takes the single still this caller has the module for, and lets the module go only once that still's program is
    /// gone, however it ended and whoever left.
    /// </summary>
    private async Task<CameraStill> TakeSingleStillAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await stills.CaptureStillAsync(request, cancellationToken);
        }
        finally
        {
            EndSingleStill();
        }
    }

    /// <summary>Lets the module go after a single still, for whoever waits to open it.</summary>
    private void EndSingleStill()
    {
        lock (_gate)
            _turn.EndStill();
    }

    /// <summary>Counts one more, or one less, who may open the camera.</summary>
    private void CountOpeners(int change)
    {
        lock (_gate)
            _turn.CountOpeners(change);
    }

    /// <summary>
    /// Waits for this caller's picture, or gives none when the camera was closed on purpose. One that gives up ends
    /// only its own wait, or the opening too when nobody else waits who may open, and then hears so once its program
    /// is gone.
    /// </summary>
    private async Task<CameraStill?> WaitAsync(FeedRun run, PictureWait wait, CancellationToken cancellationToken)
    {
        // An open camera that gave it nothing in all that time is ended. Its caller hears why once the program is
        // gone, and may still leave before that.
        if (await wait.IsOverdueAsync(cancellationToken).ConfigureAwait(false) && RunOutOfTime(run, wait))
            await run.CallOffAsync();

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
    /// Every good picture passes here, whether or not anyone waits, and the one that opens the camera clears a loss. It
    /// answers whether the camera is open with it.
    /// </summary>
    private bool Take(FeedRun run, FeedPicture picture, CameraStill still)
    {
        lock (_gate)
        {
            bool isOpen = run.Take(picture, still);
            if (isOpen) _lost = null;
            return isOpen;
        }
    }

    /// <summary>
    /// Every run's end passes here, once its program is gone or can't be ended. An open camera that failed is a loss.
    /// </summary>
    private void End(FeedRun run, CaptureFailedException? failure)
    {
        lock (_gate)
        {
            // What the reader met says more than that a caller waited too long.
            failure ??= run.Overdue;

            // An opening that failed leaves an older loss as it is, since the camera was never back.
            if (failure is not null && run.IsOpen) _lost = new CameraLoss(failure, clock.GetTimestamp());
            _run = null;
            run.End(failure);
        }
    }

    /// <summary>Deals with a caller who waited its longest, and answers whether the camera must end for it.</summary>
    private bool RunOutOfTime(FeedRun run, PictureWait wait)
    {
        lock (_gate)
            return run.RunOutOfTime(wait);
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
