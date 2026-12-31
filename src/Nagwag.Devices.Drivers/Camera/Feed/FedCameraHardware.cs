using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Feed.State;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed.Holding;
using Nagwag.Devices.Drivers.Camera.Heat;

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
public sealed class FedCameraHardware(ICameraFeedPort port, ICameraHardware stills, CameraHeat heat, FeedLimits limits,
    TimeProvider clock) : ICameraHardware, IOpensForAHolder
{
    private readonly MeasuredStills _stills = new(stills, heat);
    private readonly FedCameraState _state = new(port, stills, heat, limits, clock);

    /// <summary>Yes: a proof or an opening opens it.</summary>
    public bool CanStayOpen => true;

    /// <summary>The one it was made with, which it tells of every program and asks before each.</summary>
    public CameraHeat OwnHeat => heat;

    /// <inheritdoc />
    public bool HoldsAChild => port.HoldsAChild || _stills.HoldsAChild;

    /// <inheritdoc />
    public CameraLoss? Lost => _state.Lost;

    /// <inheritdoc />
    public CaptureFailedException? FindAnotherProgram() => _stills.FindAnotherProgram();

    /// <inheritdoc />
    public bool Allows(PictureRequest request) => _stills.Allows(request);

    /// <summary>
    /// Gives the first picture taken after this call, opening the camera for it if need be, and closes the camera again
    /// unless somebody keeps it open, or gives a single still while the heat allows no opening. It comes back only once
    /// that program is gone, and fails if it won't go.
    /// </summary>
    public async Task<CameraStill> ProveAsync(CancellationToken cancellationToken)
    {
        var (run, still) = await JoinUntilGivenAsync(WaitPurpose.Proof, cancellationToken);
        if (run is not null && _state.CloseUnlessHeld(run))
        {
            // No other picture follows it, so its number counts as a single still's does, and a missing one too.
            heat.JudgeCamera(still.SensorCelsius);
            await run.CallOffAsync();
            if (await run.Ended is { } failure) throw failure;
        }

        // The picture of a caller who left meanwhile goes to nobody, and a failure was told before this.
        cancellationToken.ThrowIfCancellationRequested();
        return still;
    }

    /// <summary>
    /// Opens the camera to stay open and gives its first good picture, or the next one when it is open already. Called
    /// off before that picture, it leaves open only what somebody else opened. While the heat allows no opening it is
    /// refused, which is no failure.
    /// </summary>
    public async Task<CameraStill> OpenAsync(CancellationToken cancellationToken)
    {
        var (_, still) = await JoinUntilGivenAsync(WaitPurpose.Opening, cancellationToken);
        return still;
    }

    /// <inheritdoc />
    async Task<CameraStill> IOpensForAHolder.OpenAsync(IPictureHolder holder, CancellationToken cancellationToken)
    {
        var (_, still) = await JoinUntilGivenAsync(WaitPurpose.Opening, cancellationToken, holder);
        return still;
    }

    /// <inheritdoc />
    Task IOpensForAHolder.CloseAsync(IPictureHolder holder) => CloseAsync(_state.TakeRunToClose(holder));

    /// <summary>
    /// Gives a single still at rest, as it is asked for, or the open camera's next picture, which is always the usual
    /// one. It opens nothing, and never waits for a camera that is busy or was lost: it throws that instead.
    /// </summary>
    public async Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_state.JoinOrTakeTheRest(request) is not { } joined)
            return await TakeSingleStillAsync(() => _stills.CaptureStillAsync(request, cancellationToken));

        var still = await WaitAsync(joined.Run, joined.Wait, cancellationToken);

        // It may have come just as its caller left, and then it goes to nobody.
        cancellationToken.ThrowIfCancellationRequested();

        // None comes when the camera was closed on purpose under it.
        return still ?? throw new CameraBusyException();
    }

    /// <summary>
    /// Closes the camera if it is open, and comes back only once its program is gone, or throws when it couldn't be
    /// ended. A proof or an opening that still waits, or that comes after, opens it again.
    /// </summary>
    public Task CloseAsync() => CloseAsync(_state.TakeRunToClose());

    /// <summary>
    /// Ends this run, which counts for nobody any more, and comes back only once its program is gone; with none it only
    /// makes sure that no earlier program is there still.
    /// </summary>
    private async Task CloseAsync(FeedRun? run)
    {
        if (run is null)
        {
            // Nothing is open, but an earlier program may still be there.
            if (HoldsAChild) throw new CaptureFailedException(CameraCause.Unreapable);
            return;
        }

        // Whatever else it ended on, its program is gone.
        await run.CallOffAsync();
        if (await run.Ended is { Cause: CameraCause.Unreapable } failure) throw failure;
    }

    /// <inheritdoc />
    public Task StopAsync()
    {
        // Before the closing, so nobody who waits can open the camera again behind it.
        _state.Stop();
        return CloseAsync();
    }

    /// <summary>
    /// Waits on the camera until it gives this proof or opening a picture, opening it if need be and again each time it
    /// is closed on purpose under it, unless that was the stop, and says which run gave it, or none for a proof that
    /// took a single still.
    /// </summary>
    private async Task<(FeedRun? Run, CameraStill Still)> JoinUntilGivenAsync(WaitPurpose purpose,
        CancellationToken cancellationToken, IPictureHolder? holder = null)
    {
        // From here until it leaves no new single still goes before it.
        _state.CountOpeners(1);
        try
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var entry = _state.JoinOrOpen(purpose, holder);
                if (entry.InTheWay is { } inTheWay)
                    await inTheWay.WaitAsync(cancellationToken);
                else if (entry.Joined is not { } joined)
                    return (null, await TakeSingleStillAsync(() => _stills.ProveAsync(cancellationToken),
                        isProof: true));
                else if (await WaitAsync(joined.Run, joined.Wait, cancellationToken) is { } still)
                    return (joined.Run, still);
            }
        }
        finally
        {
            _state.CountOpeners(-1);
        }
    }

    /// <summary>
    /// Takes the single still this caller has the module for, and lets the module go only once that still's program is
    /// gone, however it ended and whoever left.
    /// </summary>
    private async Task<CameraStill> TakeSingleStillAsync(Func<Task<CameraStill>> takeAsync, bool isProof = false)
    {
        bool provedTheCamera = false;
        try
        {
            var still = await takeAsync();
            provedTheCamera = isProof;
            return still;
        }
        finally
        {
            _state.EndSingleStill(provedTheCamera);
        }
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
        if (await wait.IsOverdueAsync(cancellationToken).ConfigureAwait(false) && _state.RunOutOfTime(run, wait))
            await run.CallOffAsync();

        // Whoever comes first ends this, and the lock says who that was, so a picture and a call-off never both win.
        Task still = wait.Still.WaitAsync(cancellationToken);
        await still.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (wait.Still.IsCompleted) return await wait.Still;

        if (_state.GiveUp(run, wait))
        {
            await run.CallOffAsync();
            if (await run.Ended is { } failure) throw failure;
        }

        // Its picture may have come just before it gave up. It is then given, since the camera is open on it, and an
        // opening must hear that.
        if (wait.Still.IsCompleted) return await wait.Still;
        throw new OperationCanceledException(cancellationToken);
    }
}
