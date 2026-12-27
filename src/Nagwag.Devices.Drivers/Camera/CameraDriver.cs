using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Drivers.Camera;

/// <summary>
/// The camera module on a head with no motor: stills through the camera's port, taken only once a still at the start
/// has proved the module, and a head that stays at home. A failed still holds the module down until a trial still comes
/// back, and a stop calls off a still in flight and fails if a child is left.
/// </summary>
/// <remarks>
/// Ports and Adapters: the driver is written once over <see cref="ICameraHardware"/>, so the pretend hardware and the
/// still utility on the board run the very same code, and a port's failure reaches the device as the module's fault.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class CameraDriver : ICamera, IQualifies, IProvesAgain, IStops
{
    /// <summary>A head with no motor can face only its home.</summary>
    private static readonly AimReach HomeAlone = new(new AngleRange(0, 0), new AngleRange(0, 0));

    /// <summary>The head's health while it has no motor to turn it.</summary>
    private static readonly PartHealth HeadWithoutMotor =
        new(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault);

    private readonly CancellationTokenSource _stopping = new();
    private readonly CameraModuleState _state;
    private readonly ICameraHardware _hardware;
    private readonly ICameraJournal _journal;
    private readonly TimeProvider _clock;

    /// <summary>A driver over this camera hardware, noting what it finds here and timing by this clock.</summary>
    public CameraDriver(ICameraHardware hardware, ICameraJournal journal, TimeProvider clock)
    {
        _state = new CameraModuleState(clock);
        _hardware = hardware;
        _journal = journal;
        _clock = clock;
    }

    /// <summary>The head never moves, so it always faces home.</summary>
    public AimAngles Aim => AimAngles.Home;

    /// <summary>Home alone, on both axes.</summary>
    public AimReach Reach => HomeAlone;

    /// <inheritdoc />
    public PictureLimits Limits => PictureLimits.Provisional;

    /// <summary>
    /// Takes one usual still and lets it go, proving the module; a still that fails leaves the module down for its
    /// reason until the device starts again.
    /// </summary>
    public async Task QualifyAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Said once a start, before the still, so the log tells why the head refuses whether or not the still works.
        Note(new CameraNote(DevicePart.HeadPosition, CameraFinding.HeadHasNoMotor));
        await TakeStillAsync(_hardware.ProveAsync, cancellationToken);

        // A still that came back after the caller gave up counts for nothing, so no capture is let in on it.
        cancellationToken.ThrowIfCancellationRequested();
        _state.MarkQualified();
    }

    /// <summary>
    /// Whether a trial still may be taken now: a still failed after a good start, or the open camera was lost, and the
    /// camera has rested since. Ask it in every state, since asking while a program is held is what starts the rest
    /// again.
    /// </summary>
    public bool IsTrialDue => _state.IsTrialDue(_hardware.HoldsAChild, _hardware.Lost);

    /// <summary>
    /// Takes one usual still and lets it go, when a trial is due. One that comes back makes the module ok again, one
    /// that fails holds it down for its own reason, and one called off changes nothing but when the next may come.
    /// </summary>
    public async Task TakeTrialAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!IsTrialDue)
            return;

        // The port forgets a loss at the first good picture, which comes before this trial has come back.
        NoteLoss();
        _state.KeepLoss(_hardware.Lost);

        // Never through the refusal a capture meets: the module is down, and this still is the only way out of that.
        await TakeStillAsync(_hardware.ProveAsync, cancellationToken);
    }

    /// <summary>
    /// Keeps a picture or a scene read that missed its deadline as the module's failure, so only a still that comes
    /// back makes it ok again. A failure held already keeps its own reason, and the head's calls change nothing.
    /// </summary>
    public void KeepTimeout(IReadOnlyList<DevicePart> parts)
    {
        if (parts.Contains(DevicePart.CameraModule))
            _state.KeepTimeout();
    }

    /// <inheritdoc />
    public async Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        NoteLoss();
        _state.ThrowUnlessOk(_hardware.HoldsAChild, _hardware.Lost);

        // Past its limits the driver refuses on its own: the still utility sends the lens anywhere without a word.
        if (!Limits.Allows(request))
            throw new ArgumentOutOfRangeException(nameof(request), request, null);

        var before = _clock.GetUtcNow();
        var still = await TakeStillAsync(calledOff => _hardware.CaptureStillAsync(request, calledOff),
            cancellationToken);

        // A caller who gave up while the still was taken gets no picture, and nothing is noted of its time.
        cancellationToken.ThrowIfCancellationRequested();
        var after = _clock.GetUtcNow();
        return new CameraFrame(still.Jpeg, StampOf(still, before, after), still.Reading);
    }

    /// <summary>
    /// Takes one usual still, as a capture does, and answers that it can't judge it: no way of judging this camera's
    /// frames has been measured, so a level is never guessed. A busy camera gives none, and answers the same.
    /// </summary>
    public async Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        NoteLoss();
        _state.ThrowUnlessOk(_hardware.HoldsAChild, _hardware.Lost);
        try
        {
            await TakeStillAsync(calledOff => _hardware.CaptureStillAsync(PictureRequest.Usual, calledOff),
                cancellationToken);
        }
        catch (CameraBusyException)
        {
            // No frame came to judge, and nothing is wrong with the module.
        }

        return SceneLight.Unknown;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<IReadOnlyList<PartHealth>>(cancellationToken);

        // The health round comes whether or not anybody asks for a picture, so no loss stays unsaid for long.
        NoteLoss();
        var module = _state.Health(_hardware.HoldsAChild, _hardware.Lost);
        return Task.FromResult<IReadOnlyList<PartHealth>>([module, HeadWithoutMotor]);
    }

    /// <summary>
    /// The head has no motor and stays at home, so every aim fails as its hardware fault, as its health says.
    /// </summary>
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled(cancellationToken);

        // Before the reach is asked, as for any head that can't move, so even home is never said to be reached.
        return Task.FromException(new PartFailedException(DevicePart.HeadPosition, PartReason.HardwareFault));
    }

    /// <summary>
    /// Refuses every still from now on, calls off any in flight, closes a camera kept open and waits, until its
    /// deadline, for every child to be gone; one it can't see gone fails the stop as the module's hardware fault. A
    /// second stop does nothing.
    /// </summary>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        // Nobody may ask anything after this.
        NoteLoss();
        if (_state.TakeTheStop() is not { } inFlight)
            return;

        await _stopping.CancelAsync();

        // The camera is closed even when the stills used up the deadline, so an open one is never left running.
        bool stillsEnded = await HasEndedAsync(inFlight, cancellationToken);
        bool closed = await HasEndedAsync(_hardware.StopAsync(), cancellationToken);

        // The port is asked only once every still has ended, so a child the last of them left behind is counted too.
        if (stillsEnded && closed && !_hardware.HoldsAChild)
            return;

        _state.MarkUnreaped();
        Note(new CameraNote(DevicePart.CameraModule, CameraFinding.ChildOutlivedStop));
        throw new PartFailedException(DevicePart.CameraModule, PartReason.HardwareFault);
    }

    /// <summary>
    /// Takes one still through the port, as a proof or a capture, called off by the caller or the stop, and keeps what
    /// it shows of the module; a failure the port names reaches the caller as the module's fault.
    /// </summary>
    private async Task<CameraStill> TakeStillAsync(Func<CancellationToken, Task<CameraStill>> takeAsync,
        CancellationToken cancellationToken)
    {
        var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _state.Enter(ended.Task);
        try
        {
            using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _stopping.Token);
            var still = await takeAsync(bounded.Token);
            if (_state.KeepStill())
                Note(new CameraNote(DevicePart.CameraModule, CameraFinding.ModuleProvedAgain));
            return still;
        }
        catch (CaptureFailedException failed)
        {
            // Kept, then noted, then thrown, so a journal that goes wrong can never stand in for the failure.
            _state.KeepFailure(failed.Reason);

            // Everyone who waited on a lost camera hears of that one loss, which is noted once and as no failed still.
            NoteLoss();
            if (!_state.IsNoted(failed))
                Note(new CameraNote(DevicePart.CameraModule, CameraFinding.StillFailed, failed));
            throw new PartFailedException(DevicePart.CameraModule, failed.Reason, failed.Detail);
        }
        finally
        {
            _state.Leave(ended.Task);
            ended.SetResult();
        }
    }

    /// <summary>
    /// When the picture was taken: the sensor's own time when it is proven or falls within the call, else the reading
    /// before the still, the earliest the exposure could be, noting why.
    /// </summary>
    private DateTimeOffset StampOf(CameraStill still, DateTimeOffset before, DateTimeOffset after)
    {
        // The reading after is always late, by the encode, the write and the exit, so it is never the stamp; the one
        // before errs early, which makes movement after the picture a new event rather than one it covered.
        if (still.SensorTimeUtc is not { } exposed)
            return MissingSensorTime(before);

        // A proven time was worked out after any jump of the clock, which these two readings may stand around.
        if (!still.IsTimeProven && (exposed < before || exposed > after))
            return OutsideTheCall(exposed, before);

        _state.MarkSensorTimeSeen();
        return exposed;
    }

    /// <summary>The reading before the still, noting the sensor time only when it has just gone missing.</summary>
    private DateTimeOffset MissingSensorTime(DateTimeOffset before)
    {
        if (_state.TakeMissingSensorTime())
            Note(new CameraNote(DevicePart.CameraModule, CameraFinding.SensorTimeMissing));
        return before;
    }

    /// <summary>The reading before the still, noting the sensor time that fell outside the call, every time.</summary>
    private DateTimeOffset OutsideTheCall(DateTimeOffset exposed, DateTimeOffset before)
    {
        Note(new CameraNote(DevicePart.CameraModule, CameraFinding.SensorTimeOutsideCall, SensorTimeUtc: exposed));
        return before;
    }

    /// <summary>Notes the loss of the open camera the port tells of, once for each loss.</summary>
    private void NoteLoss()
    {
        if (_hardware.Lost is { } lost && _state.TakeNewLoss(lost))
            Note(new CameraNote(DevicePart.CameraModule, CameraFinding.CameraLost, lost.Failure));
    }

    /// <summary>Sends the journal a note, outside the state's lock; what the journal does wrong is its own.</summary>
    private void Note(CameraNote note)
    {
        try
        {
            _journal.Write(note);
        }
        catch (Exception)
        {
            // The journal is the program's; a failure to write a note never changes what the camera does.
        }
    }

    /// <summary>Whether what the stop waits for ended well before the deadline.</summary>
    private static async Task<bool> HasEndedAsync(Task ending, CancellationToken cancellationToken)
    {
        // It may still fail once this has left at the deadline, and somebody must see that too.
        _ = SeeTheEndOfAsync(ending);
        try
        {
            await ending.WaitAsync(cancellationToken);
            return true;
        }
        catch (CaptureFailedException)
        {
            // The port couldn't see the open camera's program gone.
            return false;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The deadline came first: the child may still hold the camera, so it is never taken as gone.
            return false;
        }
    }

    /// <summary>Waits for this to end, however long it takes, so a failure after its caller left is seen.</summary>
    private static async Task SeeTheEndOfAsync(Task ending) =>
        await ending.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
}
