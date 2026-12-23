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
    private readonly TaskCompletionSource<Ending> _end = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly SteadyRun.Reading _asked = SteadyRun.Reading.Of(aim);
    private readonly Dictionary<AimAxis, int> _trims = Enum.GetValues<AimAxis>().ToDictionary(axis => axis, _ => 0);
    private Phase _reached;
    private PartReason? _failure;
    private HeadFinding _finding;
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
        switch (_reached, run.Settled)
        {
            case (_, { } settled) when EndsAt(settled):
                Finish(settled);
                break;
            case (Phase.Waiting, { } settled):
                Begin(settled);
                break;
            case (Phase.Moving, _) when _isGivenUp:
                Hold(null, HeadFinding.TurnGivenUp);
                break;
            case (Phase.Moving, { } settled) when HasMissed(settled):
                LetGoOfWhatMissed(settled);
                break;
            case (Phase.Moving, _) when _isPastItsBound:
                Hold(PartReason.NoResponse, HeadFinding.TurnOutOfTime);
                break;
            case (Phase.Moving, { } settled):
                Trim(settled);
                break;
        }
    }

    /// <summary>
    /// Begins to end it for this reason, now that a protection has just let a motor go. A turn on its way holds the
    /// other motor first, if that one still has a pulse, and one that ends already keeps its own reason.
    /// </summary>
    public void Trip(PartReason reason)
    {
        switch (_reached)
        {
            case Phase.Waiting:
                // It sent nothing, so the other motor keeps the pulse it has.
                BeginToEnd(reason, FindingOf(reason));
                break;
            case Phase.Moving:
                Hold(reason, FindingOf(reason));
                break;
        }
    }

    /// <summary>Ends it at once as failed, for this reason, with nobody knowing where the head stands.</summary>
    public void Fail(PartReason reason) => Conclude(null, FindingOf(reason), FailureOf(reason));

    /// <summary>
    /// Ends it for its caller with this failure, unless it has ended already. The loop may still be busy with it.
    /// </summary>
    public bool TryCutShort(HeadFinding finding, Exception failure) => TryTell(null, finding, failure);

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
    private AimAxis[] MissedAxes(SteadyRun.Reading settled) => [.. _trims.Keys.Where(axis => Misses(axis, settled))];

    /// <summary>Whether this axis has a trim left, and one could help it.</summary>
    private bool MayTrim(AimAxis axis, SteadyRun.Reading settled) =>
        _trims[axis] < limits.TrimsPerMove && pulses.CanTrim(axis, settled, _asked);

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

            _trims[axis]++;
        }
    }

    /// <summary>Sends both motors to the aim from where they stand, or fails when they can't be.</summary>
    private void Begin(SteadyRun.Reading settled)
    {
        if (pulses.TryTurn(settled, _asked)) _reached = Phase.Moving;
        else BeginToEndForWhatStopsIt();
    }

    /// <summary>
    /// Holds the head where it was last read and begins to end for this reason, or for none when its caller gave up. A
    /// hold that can't be made ends it for what stopped the hold.
    /// </summary>
    private void Hold(PartReason? reason, HeadFinding finding)
    {
        if (pulses.TryHold()) BeginToEnd(reason, finding);
        else BeginToEndForWhatStopsIt();
    }

    /// <summary>Lets go of each motor that stands still beside its aim, and keeps the other's pulse on.</summary>
    private void LetGoOfWhatMissed(SteadyRun.Reading settled)
    {
        foreach (var axis in MissedAxes(settled)) pulses.Stop(axis);
        BeginToEnd(PartReason.BadReadings, HeadFinding.TurnMissed);
    }

    /// <summary>Begins to end it for why the head may not turn now, once a motor couldn't be sent its pulse.</summary>
    private void BeginToEndForWhatStopsIt()
    {
        var reason = state.CheckPosition().Reason ?? PartReason.HardwareFault;
        BeginToEnd(reason, FindingOf(reason));
    }

    /// <summary>
    /// Lets the turn end once the head stands still, which it gets its whole time for from now. With no reason, that
    /// end is its caller's own.
    /// </summary>
    private void BeginToEnd(PartReason? reason, HeadFinding finding)
    {
        _reached = Phase.Ending;
        _failure = reason;
        _finding = finding;
        run.AllowItsWholeTime();
    }

    /// <summary>Ends it with the head standing still: failed, given up on, or landed.</summary>
    private void Finish(SteadyRun.Reading settled)
    {
        // A turn that lands has done what was asked, even for a caller who gave up in that very pass.
        if (_failure is { } reason) Conclude(settled, _finding, FailureOf(reason));
        else if (_reached is Phase.Moving) Conclude(settled, HeadFinding.TurnLanded);
        else Conclude(settled, HeadFinding.TurnGivenUp, new OperationCanceledException(givenUp));
    }

    /// <summary>Ends it in the loop, and tells its caller.</summary>
    private void Conclude(SteadyRun.Reading? settled, HeadFinding finding, Exception? failure = null)
    {
        _reached = Phase.Ended;
        TryTell(settled, finding, failure);
    }

    /// <summary>Tells its caller how it ended and fills in its note, unless that was done already.</summary>
    private bool TryTell(SteadyRun.Reading? settled, HeadFinding finding, Exception? failure)
    {
        var note = new HeadNote(finding, clock.GetUtcNow(), NoteOf(AimAxis.Pan, settled),
            NoteOf(AimAxis.Tilt, settled))
        {
            Reason = (failure as PartFailedException)?.Reason,
            Asked = aim,
            Took = clock.GetElapsedTime(_takenAt)
        };

        return _end.TrySetResult(new Ending(note, failure));
    }

    /// <summary>What the turn's note says of this axis's motor.</summary>
    private HeadNote.Motor NoteOf(AimAxis axis, SteadyRun.Reading? settled) =>
        HeadNote.Motor.Of(limits.CalibrationOf(axis), settled?.DegreesOf(axis), _trims[axis]);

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

    /// <summary>How a turn ended: its note, and what its caller is to hear when it didn't land.</summary>
    internal sealed record Ending(HeadNote Note, Exception? Failure);
}
