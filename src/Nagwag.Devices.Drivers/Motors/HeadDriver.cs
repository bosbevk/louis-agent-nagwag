using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Drivers.Adc;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Supply;
using Nagwag.Devices.Drivers.Motors.Loop;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Drivers.Motors.Temperature;

namespace Nagwag.Devices.Drivers.Motors;

/// <summary>
/// The head's driver, over its two motors and their angle wires. It turns the head one aim at a time, from where steady
/// readings say it stands, and stops both motors whenever nobody can say.
/// </summary>
/// <remarks>
/// Ports and Adapters: the loop is written once, over <see cref="IPulseOutput"/> and <see cref="IVoltageInput"/>, so
/// the pretend motors and the real ones run the very same code. The driver tells no motor anything itself and owns no
/// port, so whoever made a port lets it go.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HeadDriver : IAimMount, IQualifies, IStops, IAsyncDisposable
{
    private readonly Lock _gate = new();
    private readonly CancellationTokenSource _stopping = new();
    private readonly CancellationToken _stopped;
    private readonly SemaphoreSlim _turns = new(1, 1);
    private readonly HeadLoop _loop;
    private readonly TemperatureReader _temperatures;
    private readonly HeadLimits _limits;
    private readonly HeadNotes _notes;
    private readonly FaultNotes _faults;
    private readonly TimeProvider _clock;
    private Task? _running;
    private Task? _reading;
    private Task? _ending;
    private bool _isStartNoted;

    /// <summary>
    /// A driver over these two motors and the two wires of the switch in their supply, within these limits, that hasn't
    /// started. Name the two motors when you make one, since swapping them would still compile.
    /// </summary>
    public HeadDriver(MotorPorts pan, MotorPorts tilt, IHeartbeatLine heartbeat, ISupplySense sense,
        HeadLimits limits, IHeadJournal journal, TimeProvider clock)
    {
        // Kept apart from its source, which the stop lets go of while a late aim may still ask.
        _stopped = _stopping.Token;
        _limits = limits;
        _notes = new HeadNotes(journal);
        _faults = new FaultNotes(_notes);
        _clock = clock;
        State = new HeadState(limits, clock);
        _temperatures = new TemperatureReader(pan.Probe, tilt.Probe, limits, clock);
        _loop = new HeadLoop(pan.Pulse, pan.Angle, tilt.Pulse, tilt.Angle, _temperatures, heartbeat, sense, State,
            _faults, limits, clock);
    }

    /// <summary>What the driver holds of the head.</summary>
    internal HeadState State { get; }

    /// <summary>How many of the loop's passes have ended, for a test whose clock moves on only between two.</summary>
    internal int PassesEnded => _loop.PassesEnded;

    /// <summary>How many rounds of the motors' temperatures have ended, for the same tests.</summary>
    internal int TemperatureRoundsEnded => _temperatures.RoundsEnded;

    /// <summary>Whether the loop has no pass under way or due, for the same tests.</summary>
    internal bool IsLoopAtRest => _loop.IsAtRest;

    /// <summary>Whether no round of temperatures is under way and no read still out, for the same tests.</summary>
    internal bool IsReaderAtRest => _temperatures.IsAtRest;

    /// <summary>Whether the start is decided, which its caller hears a moment later, for the same tests.</summary>
    internal bool IsStartDecided => _loop.FirstVerdict.IsCompleted;

    /// <summary>The end of the turn the loop has to carry, or none, for the same tests.</summary>
    internal Task? TurnInHand => _loop.TurnInHand;

    /// <inheritdoc />
    public AimAngles Aim => State.Aim;

    /// <inheritdoc />
    public AimReach Reach => _limits.Reach;

    /// <summary>
    /// Stops both motors, checks the switch in their supply, and waits until the head is steady and both motors are
    /// known to be cool, turning nothing. One that fails goes on being watched, and unless its hardware is at fault it
    /// may get ready later, while one its caller gives up on is stopped for good. Asked again, a start that failed says
    /// the same.
    /// </summary>
    public async Task QualifyAsync(CancellationToken cancellationToken)
    {
        StartVerdict.Ending? ended = null;
        try
        {
            if (TryStartTheLoop()) ended = await _loop.FirstVerdict.WaitAsync(cancellationToken);

            // Once more, for a caller who gave up just as the head settled.
            cancellationToken.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException)
        {
            // Not waited for, since a motor that hangs would hold the caller who has just left.
            _ = SignalTheStop();
            NoteTheStart(HeadFinding.StartGivenUp, null, null);
            throw;
        }

        // The stop is asked for first and by itself, since stalls lock the head out with the same reason. A stop wins,
        // a failed start keeps its own fault, and one that has come since fails a good start. A stop never clears, so
        // one that comes between the two looks is still seen by the second.
        var itsOwn = State.IsStopped ? null : ended?.Fault;
        var fault = itsOwn ?? State.FirstFault;
        NoteTheStart(FindingOf(fault), fault, ended?.Settled);
        if (fault is not null) throw Failure(fault.Reason);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        cancellationToken.IsCancellationRequested
            ? Task.FromCanceled<IReadOnlyList<PartHealth>>(cancellationToken)
            : Task.FromResult(State.CheckHealth());

    /// <inheritdoc />
    public async Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfRefused(aim);

        // One turn at a time. The caller's token and the head's stop both end the wait.
        using var givenUp = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _stopped);
        await _turns.WaitAsync(givenUp.Token);
        HeadTurn.Ending ending;
        try
        {
            // Looked at again, since the turn before this one may have ended in a fault, or in the head's stop.
            _stopped.ThrowIfCancellationRequested();
            ThrowIfRefused(aim);
            ending = await TurnAsync(aim, cancellationToken);

            // Before the next turn may begin, so the notes of two turns never change places. What this note leaves out
            // is noted here too and not by the loop, which may hang for good.
            _notes.Hand(ending.Note);
            _faults.EndTurn(ending.Fault);
        }
        finally
        {
            _turns.Release();
        }

        if (ending.Failure is { } failure) throw failure;
    }

    /// <summary>
    /// Stops both motors and ends all the driver's work, and walks away as a cancellation when the caller's token ends,
    /// even from a motor or a probe that hangs. It fails when a motor couldn't be stopped, and a second stop says the
    /// same and tells neither.
    /// </summary>
    public Task StopAsync(CancellationToken cancellationToken) => SignalTheStop().WaitAsync(cancellationToken);

    /// <summary>Signals the stop, and waits for nothing that may hang.</summary>
    public ValueTask DisposeAsync()
    {
        SignalTheStop();
        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Refuses an aim with all that health says against the head, and only then as past its reach.
    /// </summary>
    private void ThrowIfRefused(AimAngles aim)
    {
        var position = State.CheckPosition();
        if (position.Reason is { } reason)
            throw new PartFailedException(position.Part, reason, beside: position.Beside);
        if (!Reach.Allows(aim)) throw new ArgumentOutOfRangeException(nameof(aim), aim, null);
    }

    /// <summary>
    /// Hands the loop one turn and says how it ended. It never waits longer than a turn can take, whatever the loop
    /// does.
    /// </summary>
    private async Task<HeadTurn.Ending> TurnAsync(AimAngles aim, CancellationToken cancellationToken)
    {
        _faults.BeginTurn();
        var turn = _loop.Ask(aim, cancellationToken);
        try
        {
            await Task.WhenAny(turn.End, _loop.End).WaitAsync(_limits.LongestCall, _clock);
        }
        catch (TimeoutException)
        {
            // Told below, since a turn that ended at the last moment still counts.
        }

        if (!turn.End.IsCompleted) CutShort(turn);
        return await turn.End;
    }

    /// <summary>Ends a turn the loop gave no end to, for the head's stop or because the loop never answered.</summary>
    private void CutShort(HeadTurn turn)
    {
        // A loop that has ended told both motors to stop first, so the call can say it was the head's stop.
        if (_loop.End.IsCompleted && _stopped.IsCancellationRequested)
            turn.CutShortForTheStop(_stopped);
        else if (turn.TryCutShortUnanswered())
            State.LosePosition();
    }

    /// <summary>The note's own code for a start that ended with this fault of the head, or none.</summary>
    private HeadFinding FindingOf(HeadFault? fault) => fault switch
    {
        null => HeadFinding.StartPassed,
        { Reason: PartReason.PositionLost } => HeadFinding.StartNeverSteady,

        // One that names no motor is the supply's. A motor's own is a stop that failed, since a start sends no pulse.
        { Reason: PartReason.HardwareFault, Axis: null } => _loop.SupplyCheck.Fault ?? HeadFinding.StartStopFailed,
        { Reason: PartReason.HardwareFault } => HeadFinding.StartStopFailed,

        // Before a first turn nothing locks the head out but its own stop.
        { Reason: PartReason.ProtectionLockout } => HeadFinding.StartGivenUp,
        _ => HeadFinding.StartNotKnownCool
    };

    /// <summary>
    /// Notes how the head's one start ended, once however often it is asked for, and never when it didn't begin.
    /// </summary>
    private void NoteTheStart(HeadFinding finding, HeadFault? fault, SteadyRun.Reading? settled)
    {
        if (!TakeTheStartsNote()) return;

        var note = new HeadNote(finding, _clock.GetUtcNow(), NoteOf(AimAxis.Pan), NoteOf(AimAxis.Tilt))
        {
            Reason = fault?.Reason,
            Axis = fault?.Axis,
            SwitchOpenedAfter = _loop.SupplyCheck.OpenedAfter
        };
        _notes.Hand(note);
        _faults.EndStart(fault);
        return;

        HeadNote.Motor NoteOf(AimAxis axis) =>
            HeadNote.Motor.Of(_limits.CalibrationOf(axis), settled?.DegreesOf(axis), trims: 0);
    }

    /// <summary>Whether the start's one note is still to be written. Only the first to ask is told so.</summary>
    private bool TakeTheStartsNote()
    {
        lock (_gate)
        {
            bool isOwed = _running is not null && !_isStartNoted;
            _isStartNoted |= isOwed;
            return isOwed;
        }
    }

    /// <summary>Starts the loop the first time it is asked, and says no once the driver was stopped.</summary>
    private bool TryStartTheLoop()
    {
        lock (_gate)
        {
            if (_ending is not null) return false;

            // With the start's first act and not after it, or a restart would forget that a motor is warm.
            _reading ??= _temperatures.RunAsync(_stopping.Token);

            // A real thread of its own: a motor that hangs holds it, and never one the rest of the program needs.
            _running ??= Task.Factory.StartNew(() => _loop.Run(_stopping.Token), CancellationToken.None,
                TaskCreationOptions.LongRunning, TaskScheduler.Default);
            return true;
        }
    }

    /// <summary>Marks the driver stopped, for good, and gives the loop's end to wait for.</summary>
    private Task SignalTheStop()
    {
        lock (_gate)
        {
            State.MarkStopped();
            return _ending ??= EndTheWorkAsync(_running, _reading);
        }
    }

    /// <summary>
    /// Tells the loop and the temperature reader to end, and waits for both. It fails when a motor isn't off once the
    /// loop has ended.
    /// </summary>
    private async Task EndTheWorkAsync(Task? running, Task? reading)
    {
        await _stopping.CancelAsync();
        if (running is not null) await running;

        // Asked once both motors have been told, and before a probe that may hang, since a motor that may still have a
        // pulse is the worse news. A driver that never started told neither, so none failed it.
        if (running is not null && !State.Pulses.AreBothOff) throw Failure(PartReason.HardwareFault);

        // A read that hangs is never called done, so whoever stops the head hears of it when its own time is up.
        if (reading is not null) await reading;
        _stopping.Dispose();
    }

    /// <summary>The failure of the head's position, for this reason.</summary>
    private static PartFailedException Failure(PartReason reason) => new(DevicePart.HeadPosition, reason);
}
