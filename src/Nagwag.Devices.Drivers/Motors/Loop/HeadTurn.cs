using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Notes;

namespace Nagwag.Devices.Drivers.Motors.Loop;

/// <summary>
/// One aim, from a steady head to its end. The caller waits for that end, and the loop carries it one pass at a time.
/// </summary>
internal sealed class HeadTurn(
    AimAngles aim,
    CancellationToken givenUp,
    SteadyRun run,
    HeadPulses pulses,
    HeadState state,
    HeadLimits limits,
    TimeProvider clock)
{
    // Why a turn ends that no fault of the head's ends: its own caller, its own time, or a motor beside its aim.
    private static readonly Cause GivenUp = new(HeadFinding.TurnGivenUp);
    private static readonly Cause OutOfTime = new(HeadFinding.TurnOutOfTime, PartReason.NoResponse);
    private static readonly Cause Missed = new(HeadFinding.TurnMissed, PartReason.BadReadings);

    private readonly TaskCompletionSource<Ending> _end = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly SteadyRun.Reading _asked = SteadyRun.Reading.Of(aim);

    // Swapped whole, since a caller whose turn got no answer reads it while the loop may still count.
    private volatile Trims _trims = Trims.None;
    private Phase _reached;
    private Cause _cause = GivenUp;
    private long _takenAt = clock.GetTimestamp();
    private bool _isGivenUp;
    private bool _isPastItsBound;

    /// <summary>How far a turn has come.</summary>
    private enum Phase
    {
        /// <summary>It waits for a steady head, and no pulse was sent for it.</summary>
        Waiting,

        /// <summary>Its pulses are on, and the head is on its way.</summary>
        Moving,

        /// <summary>It is held or let go, and waits for the head to stand still.</summary>
        Ending,

        /// <summary>Its caller was told how it ended.</summary>
        Ended
    }

    /// <summary>Done once the turn has ended, saying how. It never fails itself.</summary>
    public Task<Ending> End => _end.Task;

    /// <summary>Whether the head is on its way, so nobody expects it to stand still.</summary>
    public bool IsMoving => _reached is Phase.Moving;

    /// <summary>Whether its caller was told how it ended.</summary>
    public bool HasEnded => _reached is Phase.Ended;

    /// <summary>
    /// Whether this pass ends the turn with a hold, unless a motor is let go first. A turn that lands isn't held.
    /// </summary>
    public bool IsAboutToHold =>
        IsMoving && (_isGivenUp || _isPastItsBound) && !(run.Settled is { } settled && EndsAt(settled));

    /// <summary>Starts the time it has to land.</summary>
    public void Take() => _takenAt = clock.GetTimestamp();

    /// <summary>
    /// Looks, once in each pass, whether its caller has given up and whether its time is up. The whole pass goes by
    /// that one answer, so a caller who gives up in the middle of it is heard in the next.
    /// </summary>
    public void Look()
    {
        _isGivenUp = givenUp.IsCancellationRequested;
        _isPastItsBound = clock.GetElapsedTime(_takenAt) >= limits.MoveBound;
    }

    /// <summary>Takes this turn as far as the pass's readings, and its last look, allow.</summary>
    public void Carry()
    {
        // This pass has found that nobody knows where the head stands, so its reading must not end the turn. The loop
        // fails it once both motors were told to stop, or the head's stop ends it.
        if (state.IsPositionLost) return;

        switch (_reached, run.Settled)
        {
            case (_, { } settled) when EndsAt(settled):
                Finish(settled);
                break;
            case (Phase.Waiting, { } settled):
                Begin(settled);
                break;
            case (Phase.Moving, _) when _isGivenUp:
                Hold(GivenUp);
                break;
            case (Phase.Moving, { } settled) when HasMissed(settled):
                LetGoOfWhatMissed(settled);
                break;
            case (Phase.Moving, _) when _isPastItsBound:
                Hold(OutOfTime);
                break;
            case (Phase.Moving, { } settled):
                Trim(settled);
                break;
        }
    }

    /// <summary>
    /// Begins to end it for this fault, now that a protection has just let a motor go. A turn on its way holds the
    /// other motor first, if that one still has a pulse, and one that ends already keeps its own reason.
    /// </summary>
    public void Trip(HeadFault fault)
    {
        switch (_reached)
        {
            case Phase.Waiting:
                // It sent nothing, so the other motor keeps the pulse it has.
                BeginToEnd(CauseOf(fault));
                break;
            case Phase.Moving:
                Hold(CauseOf(fault));
                break;
        }
    }

    /// <summary>Ends it at once as failed, for this fault, with nobody knowing where the head stands.</summary>
    public void Fail(HeadFault fault) => Conclude(null, CauseOf(fault));

    /// <summary>Ends it for its caller because the head was stopped, unless it has ended already.</summary>
    public void CutShortForTheStop(CancellationToken stopped) =>
        TryTell(null, HeadFinding.TurnStopped, new OperationCanceledException(stopped), null);

    /// <summary>
    /// Ends it for its caller because the loop gave no answer, unless it has ended already. The loop may still be busy
    /// with it.
    /// </summary>
    public bool TryCutShortUnanswered()
    {
        var lost = new HeadFault(PartReason.PositionLost);
        return TryTell(null, HeadFinding.TurnUnanswered, FailureOf(lost.Reason), lost);
    }

    /// <summary>Whether a head that stands still here is all this turn still waits for.</summary>
    private bool EndsAt(SteadyRun.Reading settled) => _reached switch
    {
        Phase.Waiting => _isGivenUp,
        Phase.Moving => settled.ToAim() == aim,
        Phase.Ending => true,
        _ => false
    };

    /// <summary>Whether this axis stands still beside its aim, in whole degrees.</summary>
    private bool Misses(AimAxis axis, SteadyRun.Reading settled) =>
        !SteadyRun.Reading.Of(settled.ToAim()).DegreesOf(axis).Equals(_asked.DegreesOf(axis));

    /// <summary>
    /// Whether the head stands still where its pulses ask, with a motor beside its aim that no trim can bring onto it.
    /// </summary>
    private bool HasMissed(SteadyRun.Reading settled) =>
        pulses.AreFollowed(settled) && MissedAxes(settled).Any(axis => !MayTrim(axis, settled));

    /// <summary>The axes that stand still beside their aim.</summary>
    private AimAxis[] MissedAxes(SteadyRun.Reading settled) =>
        [.. Enum.GetValues<AimAxis>().Where(axis => Misses(axis, settled))];

    /// <summary>Whether this axis has a trim left, and one could help it.</summary>
    private bool MayTrim(AimAxis axis, SteadyRun.Reading settled) =>
        _trims.CountOf(axis) < limits.TrimsPerMove && pulses.CanTrim(axis, settled, _asked);

    /// <summary>Trims each motor that stands still beside its aim, and leaves alone one that is far from it.</summary>
    private void Trim(SteadyRun.Reading settled)
    {
        foreach (var axis in MissedAxes(settled).Where(axis => MayTrim(axis, settled)))
        {
            if (!pulses.TryTrim(axis, settled, _asked))
            {
                BeginToEndForWhatStopsIt();
                return;
            }

            _trims = _trims.WithOneMore(axis);
        }
    }

    /// <summary>Sends both motors to the aim from where they stand, or fails when they can't be.</summary>
    private void Begin(SteadyRun.Reading settled)
    {
        if (pulses.TryTurn(settled, _asked)) _reached = Phase.Moving;
        else BeginToEndForWhatStopsIt();
    }

    /// <summary>
    /// Holds the head where it was last read and begins to end for this cause. A hold that can't be made ends it for
    /// what stopped the hold.
    /// </summary>
    private void Hold(Cause cause)
    {
        if (pulses.TryHold()) BeginToEnd(cause);
        else BeginToEndForWhatStopsIt();
    }

    /// <summary>Lets go of each motor that stands still beside its aim, and keeps the other's pulse on.</summary>
    private void LetGoOfWhatMissed(SteadyRun.Reading settled)
    {
        foreach (var axis in MissedAxes(settled)) pulses.Stop(axis);
        BeginToEnd(Missed);
    }

    /// <summary>Begins to end it for why the head may not turn now, once a motor couldn't be sent its pulse.</summary>
    private void BeginToEndForWhatStopsIt() =>
        BeginToEnd(CauseOf(state.FirstFault ?? new HeadFault(PartReason.HardwareFault)));

    /// <summary>
    /// Lets the turn end once the head stands still, which it gets its whole time for from now.
    /// </summary>
    private void BeginToEnd(Cause cause)
    {
        _reached = Phase.Ending;
        _cause = cause;
        run.AllowItsWholeTime();
    }

    /// <summary>Ends it with the head standing still: failed, given up on, or landed.</summary>
    // A turn that lands has done what was asked, even for a caller who gave up in that very pass. It never began to
    // end, so it has no cause of its own.
    private void Finish(SteadyRun.Reading settled) =>
        Conclude(settled, _reached is Phase.Moving ? null : _cause);

    /// <summary>Ends it in the loop for this cause, or for none when it landed, and tells its caller.</summary>
    private void Conclude(SteadyRun.Reading? settled, Cause? cause)
    {
        _reached = Phase.Ended;
        Exception? failure = cause switch
        {
            null => null,
            { Reason: { } reason } => FailureOf(reason),
            _ => new OperationCanceledException(givenUp)
        };
        TryTell(settled, cause?.Finding ?? HeadFinding.TurnLanded, failure, cause?.Fault);
    }

    /// <summary>Tells its caller how it ended and fills in its note, unless that was done already.</summary>
    private bool TryTell(SteadyRun.Reading? settled, HeadFinding finding, Exception? failure, HeadFault? fault)
    {
        var trims = _trims;
        var note = new HeadNote(finding, clock.GetUtcNow(), NoteOf(AimAxis.Pan, settled, trims),
            NoteOf(AimAxis.Tilt, settled, trims))
        {
            Reason = (failure as PartFailedException)?.Reason,
            Axis = fault?.Axis,
            Asked = aim,
            Took = clock.GetElapsedTime(_takenAt)
        };

        return _end.TrySetResult(new Ending(note, failure, fault));
    }

    /// <summary>What the turn's note says of this axis's motor.</summary>
    private HeadNote.Motor NoteOf(AimAxis axis, SteadyRun.Reading? settled, Trims trims) =>
        HeadNote.Motor.Of(limits.CalibrationOf(axis), settled?.DegreesOf(axis), trims.CountOf(axis));

    /// <summary>What a turn ends for when this fault of the head's ends it.</summary>
    private Cause CauseOf(HeadFault fault) => new(FindingOf(fault.Reason), fault.Reason, fault);

    /// <summary>The note's own code for a turn the head's own state ended for this reason.</summary>
    private HeadFinding FindingOf(PartReason reason) => reason switch
    {
        PartReason.OverCurrent => HeadFinding.TurnStalled,
        PartReason.PositionLost => HeadFinding.TurnLostThePosition,
        PartReason.ProtectionLockout when state.IsStopped => HeadFinding.TurnStopped,
        PartReason.ProtectionLockout => HeadFinding.TurnLockedOut,
        PartReason.Overheated => HeadFinding.TurnTooWarm,

        // Only a probe gives these here: a turn that missed or ran out of time brings its own code.
        PartReason.NoResponse or PartReason.BadReadings => HeadFinding.TurnWarmthUnknown,

        // Never a throw, since this runs in the loop.
        _ => HeadFinding.TurnFaulted
    };

    /// <summary>What its caller hears when the head failed the turn for this reason.</summary>
    private static PartFailedException FailureOf(PartReason reason) => new(DevicePart.HeadPosition, reason);

    /// <summary>
    /// How a turn ended: its note, what its caller is to hear when it didn't land, and the head's fault it ended for,
    /// if one did.
    /// </summary>
    internal sealed record Ending(HeadNote Note, Exception? Failure, HeadFault? Fault);

    /// <summary>
    /// Why a turn ends before it lands: the code of its note, the reason its caller hears, or none when that caller
    /// gave up, and the head's own fault, if it was one.
    /// </summary>
    private sealed record Cause(HeadFinding Finding, PartReason? Reason = null, HeadFault? Fault = null);

    /// <summary>How often this turn has trimmed each motor's pulse.</summary>
    private sealed record Trims(int Pan, int Tilt)
    {
        /// <summary>Neither yet.</summary>
        public static Trims None { get; } = new(0, 0);

        /// <summary>How often this axis's was.</summary>
        public int CountOf(AimAxis axis) => axis is AimAxis.Pan ? Pan : Tilt;

        /// <summary>The same, with one more for this axis.</summary>
        public Trims WithOneMore(AimAxis axis) =>
            axis is AimAxis.Pan ? this with { Pan = Pan + 1 } : this with { Tilt = Tilt + 1 };
    }
}
