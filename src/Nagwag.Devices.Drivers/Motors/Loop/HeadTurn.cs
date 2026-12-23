using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;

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
    private readonly TaskCompletionSource _end = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly SteadyRun.Reading _asked = SteadyRun.Reading.Of(aim);
    private Phase _reached;
    private PartReason? _failure;
    private long _takenAt;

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

    /// <summary>Done once the turn has ended, with its failure when it has one.</summary>
    public Task End => _end.Task;

    /// <summary>Whether the head is on its way, so nobody expects it to stand still.</summary>
    public bool IsMoving => _reached is Phase.Moving;

    /// <summary>Whether its caller was told how it ended.</summary>
    public bool HasEnded => _reached is Phase.Ended;

    /// <summary>Starts the time it has to land.</summary>
    public void Take() => _takenAt = clock.GetTimestamp();

    /// <summary>Takes this turn as far as the pass's readings allow.</summary>
    public void Carry()
    {
        bool isPastItsBound = clock.GetElapsedTime(_takenAt) >= limits.MoveBound;
        switch (_reached, run.Settled)
        {
            case (_, { } settled) when EndsAt(settled):
                Finish();
                break;
            case (Phase.Waiting, { } settled):
                Begin(settled);
                break;
            case (Phase.Moving, _) when givenUp.IsCancellationRequested:
                Hold(null);
                break;
            case (Phase.Moving, { } settled) when pulses.AreFollowed(settled):
                LetGoOfWhatMissed(settled);
                break;
            case (Phase.Moving, _) when isPastItsBound:
                Hold(PartReason.NoResponse);
                break;
        }
    }

    /// <summary>Ends it at once as failed, for this reason.</summary>
    public void Fail(PartReason reason)
    {
        _reached = Phase.Ended;
        _end.TrySetException(new PartFailedException(DevicePart.HeadPosition, reason));
    }

    /// <summary>Whether a head that stands still here is all this turn still waits for.</summary>
    private bool EndsAt(SteadyRun.Reading settled) => _reached switch
    {
        Phase.Waiting => givenUp.IsCancellationRequested,
        Phase.Moving => settled.ToAim() == aim,
        Phase.Ending => true,
        _ => false
    };

    /// <summary>Whether this axis stands still beside its aim, in whole degrees.</summary>
    private bool Misses(AimAxis axis, SteadyRun.Reading settled) =>
        !SteadyRun.Reading.Of(settled.ToAim()).DegreesOf(axis).Equals(_asked.DegreesOf(axis));

    /// <summary>Sends both motors to the aim from where they stand, or fails when they can't be.</summary>
    private void Begin(SteadyRun.Reading settled)
    {
        if (pulses.TryTurn(settled, _asked)) _reached = Phase.Moving;
        else BeginToEnd(WhatStopsIt());
    }

    /// <summary>
    /// Holds the head where it was last read and begins to end for this reason, or for none when its caller gave up. A
    /// hold that can't be made ends it for what stopped the hold.
    /// </summary>
    private void Hold(PartReason? reason) => BeginToEnd(pulses.TryHold() ? reason : WhatStopsIt());

    /// <summary>Lets go of each motor that stands still beside its aim, and keeps the other's pulse on.</summary>
    private void LetGoOfWhatMissed(SteadyRun.Reading settled)
    {
        foreach (var axis in Enum.GetValues<AimAxis>().Where(axis => Misses(axis, settled))) pulses.Stop(axis);
        BeginToEnd(PartReason.BadReadings);
    }

    /// <summary>Why the head may not turn now, once a motor couldn't be sent its pulse.</summary>
    private PartReason WhatStopsIt() => state.CheckPosition().Reason ?? PartReason.HardwareFault;

    /// <summary>
    /// Lets the turn end once the head stands still, which it gets its whole time for from now. With no reason, that
    /// end is its caller's own.
    /// </summary>
    private void BeginToEnd(PartReason? reason)
    {
        _reached = Phase.Ending;
        _failure = reason;
        run.AllowItsWholeTime();
    }

    /// <summary>Ends it with the head standing still: failed, given up on, or landed.</summary>
    private void Finish()
    {
        if (_failure is { } reason)
        {
            Fail(reason);
            return;
        }

        // A turn that lands has done what was asked, even for a caller who gave up in that very pass.
        if (_reached is Phase.Moving) _end.TrySetResult();
        else _end.TrySetCanceled(givenUp);
        _reached = Phase.Ended;
    }
}
