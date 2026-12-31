using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed.Holding;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Allowing;

namespace Nagwag.Devices.Drivers.Camera.Feed.State;

/// <summary>
/// Who has the camera module now: the program that is kept open, a single still or nobody, with the last loss and
/// whether it was stopped. Everything here is read and changed under one lock, and nobody waits under it.
/// </summary>
/// <remarks>Monitor object: each method is one step under the lock, and every waiting happens at its caller.</remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class FedCameraState(ICameraFeedPort port, ICameraHardware stills, CameraHeat heat, FeedLimits limits,
    TimeProvider clock)
{
    private readonly Lock _gate = new();
    private readonly FeedReader _reader = new(port, limits, clock);

    // A run and a single still are never there together.
    private readonly StillTurn _turn = new();
    private FeedRun? _run;
    private CameraLoss? _lost;
    private bool _stopped;

    /// <summary>Why and when the open camera was lost, until a new opening's first good picture, or none.</summary>
    public CameraLoss? Lost
    {
        get
        {
            lock (_gate)
                return _lost;
        }
    }

    /// <summary>
    /// Lets a proof or an opening wait on the camera there is, or opens it, or says what must end first: a single
    /// still, or a camera being closed. While the heat allows no opening, a proof may take a single still instead, on a
    /// stopped camera too once its cooling photo is due, and an opening is refused.
    /// </summary>
    public CameraEntry JoinOrOpen(WaitPurpose purpose, IPictureHolder? holder)
    {
        lock (_gate)
        {
            ThrowIfStopped();

            // Refused before it waits for anything, since nobody waits for what won't come.
            var allowed = AskTheHeat();
            if (!(purpose is WaitPurpose.Proof ? allowed.MayProveItself : allowed.MayStayOpen)) throw allowed.Refusal();

            var ending = _turn.StillEnded ?? (_run is { IsClosing: true } closing ? closing.Ended : null);
            if (ending is not null) return CameraEntry.WaitUntil(ending);

            // One that is open though it no longer may be closes at its next picture or check, and then this one asks
            // again.
            if (_run is { } open) return CameraEntry.Join(open, open.Join(NewWait(purpose, holder)));

            if (!allowed.MayStayOpen)
            {
                BeginSingleStill();
                return CameraEntry.SingleStill;
            }

            // The feed's port refuses beside a program of its own, and knows nothing of the still's.
            if (stills.HoldsAChild) throw new CaptureFailedException(CameraCause.Unreapable);

            var wait = NewWait(purpose, holder);
            _run = new FeedRun(wait);
            heat.BeginProgram();
            Start(_run);
            return CameraEntry.Join(_run, wait);
        }
    }

    /// <summary>
    /// Lets a picture wait on the open camera, or gives nothing when the camera rests, which is then this caller's for
    /// one single still. It throws why it can do neither.
    /// </summary>
    public (FeedRun Run, PictureWait Wait)? JoinOrTakeTheRest(PictureRequest request)
    {
        lock (_gate)
        {
            ThrowIfStopped();
            if (AskTheHeat() is { MayTakeStills: false } stopped) throw stopped.Refusal();

            if (_run is { IsClosing: false } open)
            {
                ThrowUnlessTheRunGives(request, open);
                return (open, open.Join(NewWait(WaitPurpose.Picture)));
            }

            // It is closing, a single still runs, or somebody waits to open it, who goes first.
            if (_run is not null || !_turn.IsFree) throw new CameraBusyException();

            // A single still would hide the loss.
            if (_lost is { } lost) throw lost.Failure;

            BeginSingleStill();
            return null;
        }
    }

    /// <summary>
    /// Lets the module go after a single still, for whoever waits to open it. A good one that proved the camera clears
    /// an older loss, as the picture that opens it does.
    /// </summary>
    public void EndSingleStill(bool provedTheCamera)
    {
        lock (_gate)
        {
            if (provedTheCamera) _lost = null;
            _turn.EndStill();
        }
    }

    /// <summary>Counts one more, or one less, who may open the camera.</summary>
    public void CountOpeners(int change)
    {
        lock (_gate)
            _turn.CountOpeners(change);
    }

    /// <summary>Deals with a caller who waited its longest, and answers whether the camera must end for it.</summary>
    public bool RunOutOfTime(FeedRun run, PictureWait wait)
    {
        lock (_gate)
            return run.RunOutOfTime(wait);
    }

    /// <summary>Forgets a caller who gave up, and answers whether its opening must end.</summary>
    public bool GiveUp(FeedRun run, PictureWait wait)
    {
        lock (_gate)
            return run.GiveUp(wait);
    }

    /// <summary>Marks this run closing unless somebody keeps it open, and answers whether it did.</summary>
    public bool CloseUnlessHeld(FeedRun run)
    {
        // One step under the lock, so an opening either comes first and keeps it open, or finds it closing.
        lock (_gate)
        {
            if (run.IsHeld) return false;

            run.MarkClosing();
            return true;
        }
    }

    /// <summary>
    /// The run to close, whose pictures count for nobody from now on, if there is one. For a holder that is only the
    /// run held for it, never a later one.
    /// </summary>
    public FeedRun? TakeRunToClose(IPictureHolder? holder = null)
    {
        lock (_gate)
        {
            if (holder is not null && _run?.Holder != holder) return null;

            _run?.MarkClosing();
            return _run;
        }
    }

    /// <summary>Refuses everyone who asks from now on, so nothing begins after it.</summary>
    public void Stop()
    {
        lock (_gate)
            _stopped = true;
    }

    /// <summary>Refuses a call that comes after the stop, or that still waited to open the camera then.</summary>
    private void ThrowIfStopped()
    {
        if (_stopped) throw new InvalidOperationException();
    }

    /// <summary>
    /// What the camera may do now, by its heat and by whether it can be closed. The heat's lock is taken under this
    /// one, and never the other way round.
    /// </summary>
    private HeatAllowance AskTheHeat() => heat.WontClose
        ? HeatAllowance.NothingWhileItWontClose
        : HeatAllowance.ReadFrom(heat);

    /// <summary>Gives a single still its turn, which it never has beside an opened program that won't go.</summary>
    private void BeginSingleStill()
    {
        if (port.HoldsAChild) throw new CaptureFailedException(CameraCause.Unreapable);

        _turn.BeginStill();
    }

    /// <summary>
    /// Refuses a picture with settings of its own, since the program took its settings when it started. While the
    /// camera is kept open that is the caller's mistake; a check or a trial is soon over, so then it is only busy.
    /// </summary>
    private static void ThrowUnlessTheRunGives(PictureRequest request, FeedRun open)
    {
        if (request == PictureRequest.Usual) return;

        throw open.IsHeld ? new ArgumentOutOfRangeException(nameof(request)) : new CameraBusyException();
    }

    /// <summary>A caller's wait that begins now, on the camera as it is, under the lock.</summary>
    private PictureWait NewWait(WaitPurpose purpose, IPictureHolder? holder = null) =>
        new(purpose, _run is { IsOpen: true }, clock.GetTimestamp(), limits, clock) { Holder = holder };

    /// <summary>Starts this run's reader on a thread of its own, so nothing it does runs under the lock.</summary>
    private void Start(FeedRun run) => Task.Run(async () =>
    {
        var warmth = new PictureWarmth(heat, clock);
        var settled = new SettledPictures(clock);
        var failure = await _reader.ReadUntilItEndsAsync(picture => Take(run, warmth, settled, picture),
            () => Check(run, warmth), run.Closing);
        End(run, warmth, failure);
    });

    /// <summary>
    /// Every picture passes here, whether or not anyone waits. The heat hears it first and may end the run by it, and
    /// the one that opens the camera clears a loss. It answers whether the camera is open with it.
    /// </summary>
    private bool Take(FeedRun run, PictureWarmth warmth, SettledPictures settled, FeedPicture picture)
    {
        lock (_gate)
        {
            if (KeepOrClose(run, warmth.Judge(picture.SensorCelsius)))
            {
                // Only now, since a picture whose time is broken still said how warm the camera is.
                var arrived = new ArrivedPicture(picture, StillOf(picture));
                var givenOut = settled.Take(arrived);
                bool isOpen = run.Take(settled.MarkUnlessSettled(arrived), givenOut);
                if (isOpen) _lost = null;
                return isOpen;
            }
        }

        // Closed on purpose, so it is no loss, and its reader begins no other read.
        run.CallOff();
        return false;
    }

    /// <summary>
    /// Asks between the pictures, and before the first one, whether the run may stay open, and ends it when it may not.
    /// </summary>
    private void Check(FeedRun run, PictureWarmth warmth)
    {
        lock (_gate)
            if (KeepOrClose(run, warmth.JudgeNow()))
                return;

        run.CallOff();
    }

    /// <summary>
    /// Whether a run may stay open at this stage of the heat. One that may not is closed for everyone who waits, once,
    /// and its caller then calls it off outside the lock.
    /// </summary>
    private bool KeepOrClose(FeedRun run, HeatStage? stage)
    {
        var allowed = HeatAllowance.ForStage(stage);
        if (allowed.MayStayOpen) return true;
        if (run.IsClosedForHeat) return false;

        // Told first, so whoever hears the refusal finds the moment there.
        heat.HearOfAClosingForHeat();
        run.CloseForHeat(allowed);
        return false;
    }

    /// <summary>
    /// The still this picture is, with its time worked out as it arrives: the time now less the picture's age. One
    /// from later than now can't be trusted, so it is a broken one.
    /// </summary>
    private CameraStill StillOf(FeedPicture picture)
    {
        var age = clock.GetElapsedTime(picture.SensorTimestamp);
        if (age < TimeSpan.Zero) throw new CaptureFailedException(CameraCause.TimeInvalid);

        return new CameraStill(picture.Jpeg, clock.GetUtcNow() - age, PictureReading.NotSaid)
        {
            IsTimeProven = true,
            SensorCelsius = picture.SensorCelsius
        };
    }

    /// <summary>
    /// Every run's end passes here, once its program is gone or can't be ended. An open camera that failed is a loss,
    /// and what it said of its warmth as it failed is judged before anybody may open it again.
    /// </summary>
    private void End(FeedRun run, PictureWarmth warmth, CaptureFailedException? failure)
    {
        lock (_gate)
        {
            // What the reader met says more than that a caller waited too long.
            failure ??= run.Overdue;
            if (failure is not null) warmth.JudgeFailure(failure);

            // An opening that failed leaves an older loss as it is, since the camera was never back.
            if (failure is not null && run.IsOpen) _lost = new CameraLoss(failure, clock.GetTimestamp());
            _run = null;
            heat.EndProgram();
            run.End(failure);
        }
    }
}
