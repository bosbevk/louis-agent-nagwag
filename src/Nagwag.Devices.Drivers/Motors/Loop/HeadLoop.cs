using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Adc;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Supply;
using Nagwag.Devices.Drivers.Motors.Loop.Angles;
using Nagwag.Devices.Drivers.Motors.Loop.Supply;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Drivers.Motors.Protection;
using Nagwag.Devices.Drivers.Motors.Temperature;

namespace Nagwag.Devices.Drivers.Motors.Loop;

/// <summary>
/// The head's one loop, on whose thread alone a motor is ever told anything: it reads both angles once a period, says
/// where the head stands, carries the turn in hand, and stops both motors while nobody knows. A motor, an angle wire or
/// one of the supply switch's wires that throws becomes the head's fault, never the loop's end.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class HeadLoop
{
    private readonly TaskCompletionSource _end = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly AngleReader _angles;
    private readonly TemperatureReader _temperatures;
    private readonly SupplyProof _supply;
    private readonly SteadyRun _run;
    private readonly HeadPulses _pulses;
    private readonly StartVerdict _verdict;
    private readonly HeadState _state;
    private readonly FaultNotes _faults;
    private readonly HeadLimits _limits;
    private readonly TimeProvider _clock;
    private HeadTurn? _asked;
    private HeadTurn? _turn;
    private int _passesEnded;
    private Task<bool>? _nextTick;

    // Every note of a pass carries this one time, however long a motor's stop takes.
    private DateTimeOffset _passBeganUtc;

    /// <summary>
    /// A loop over these two motors, their angle wires and the two wires of the switch in their supply, which keeps
    /// what it finds in this state and has each fault noted here.
    /// </summary>
    public HeadLoop(IPulseOutput panPulse, IVoltageInput panAngle, IPulseOutput tiltPulse, IVoltageInput tiltAngle,
        TemperatureReader temperatures, IHeartbeatLine heartbeat, ISupplySense sense, HeadState state,
        FaultNotes faults, HeadLimits limits, TimeProvider clock)
    {
        _temperatures = temperatures;
        _supply = new SupplyProof(heartbeat, sense, limits, clock);
        _angles = new AngleReader(panAngle, tiltAngle, limits, clock);
        _run = new SteadyRun(limits, clock);
        _pulses = new HeadPulses(panPulse, tiltPulse, _run, new StallWatch(limits, clock), state, limits);
        _verdict = new StartVerdict(_run, state, limits, clock);
        _state = state;
        _faults = faults;
        _limits = limits;
        _clock = clock;
    }

    /// <summary>Done once the start is over, with why it failed or where the head stands.</summary>
    public Task<StartVerdict.Ending> FirstVerdict => _verdict.Given;

    /// <summary>What the start's check of the switch in the motors' supply has found so far.</summary>
    public SupplyProof.StartCheck SupplyCheck => _supply.Check;

    /// <summary>Done once the loop has ended, with both motors told to stop.</summary>
    public Task End => _end.Task;

    /// <summary>
    /// How many passes have ended, with all they tell a motor done. Nothing in the driver asks: the tests do, since
    /// their clock may move on only between two passes.
    /// </summary>
    public int PassesEnded => Volatile.Read(ref _passesEnded);

    /// <summary>
    /// Whether no pass is under way or due, or the loop has ended. Nothing in the driver asks: the tests do, before
    /// they move their clock.
    /// </summary>
    public bool IsAtRest => _end.Task.IsCompleted || Volatile.Read(ref _nextTick) is { IsCompleted: false };

    /// <summary>
    /// The end of the turn under way in the loop, or of the one that waits for it, or none. The tests ask this too.
    /// </summary>
    public Task? TurnInHand =>
        _turn is { End: { IsCompleted: false } end } ? end : Volatile.Read(ref _asked)?.End;

    /// <summary>
    /// Asks for a turn to this aim, which the next pass takes, and gives it to wait for. Ask for one at a time.
    /// </summary>
    public HeadTurn Ask(AimAngles aim, CancellationToken givenUp)
    {
        var turn = new HeadTurn(aim, givenUp, _run, _pulses, _state, _limits, _clock);
        Interlocked.Exchange(ref _asked, turn);

        return turn;
    }

    /// <summary>
    /// Runs on its caller's thread until the token is cancelled. Give it a thread of its own, since a motor that hangs
    /// holds that thread for as long as it likes.
    /// </summary>
    public void Run(CancellationToken stopping)
    {
        using var timer = new PeriodicTimer(_limits.LoopPeriod, _clock);

        try
        {
            // The start's time counts the two stops too, since either may take long.
            _verdict.Begin();

            // Before anything else is asked of a motor, whatever the last program left on.
            _pulses.StopBoth();
            do
            {
                _verdict.Look(Pass(stopping));
                Interlocked.Increment(ref _passesEnded);
            } while (WaitForTheNextPass(timer, stopping));
        }
        finally
        {
            // Nobody looks at the head any more. Kept before the stops, since either may hang.
            _state.LosePosition();

            // The last thing a motor is told too, whatever the state says: one stop too many harms none.
            _pulses.StopBoth();
            _verdict.End();
            _end.TrySetResult();

            // Last of all, since a note that can't be made must never cost a motor its stop.
            LookForFaults();
        }
    }

    /// <summary>
    /// Looks at the motors' power, reads both angles, one after the other, lets go of a motor that has stalled or isn't
    /// known to be cool, takes the turn in hand one pass further, stops both motors while nobody knows where the head
    /// stands or what a pulse does, and ends with the heartbeat's edge. It says whether the head stands steady, or has
    /// had all its time to.
    /// </summary>
    private bool Pass(CancellationToken stopping)
    {
        _passBeganUtc = _clock.GetUtcNow();

        // Before any read, so an angle is read only after a look that says whether its wire has power.
        if (!_supply.TryLook(_clock.GetTimestamp())) LetGoForTheSupply();
        if (_supply.HasPassed) _state.KeepProvenSupply();

        // Before the reads, since power that comes back while they last must find no pulse on.
        if (_supply.IsPowerGone) LoseThePosition();

        TakeWhatWasAsked();
        var angles = _angles.Read(stopping);
        bool isJudged = Judge(angles);
        _state.FinishReads();

        // Before this pass sends any pulse, a hold too, since a head that is lost is sent none.
        if (HasStoodStillWithAPulse(_clock.GetTimestamp())) _state.LosePosition();

        // Only what the reader has already found, asked once, so the whole pass goes by one answer.
        _state.KeepWarmth(_temperatures.Judge());

        // Before the turn is carried, since this pass's reading says nothing of a pulse sent after it, and a hold would
        // hide a motor that has pushed for a while.
        _turn?.Look();
        var stalls = _pulses.FindStalls(_turn is { IsAboutToHold: true });

        // Before any stop, so one that hangs can't hide what it is for. In a start or a turn, that is noted right after
        // its own note.
        LookForFaults(stalls);
        var letGoFor = _pulses.LetGoOfFaulty(stalls);

        // The turn hears of it only once every motor that must be let go is, or its hold would send one of them another
        // pulse.
        if (letGoFor is [var first, ..]) _turn?.Trip(first);
        _turn?.Carry();
        LetGoOfAHeadNobodyKnows();

        // Once more, for a stop that failed, since a pass whose read hung goes no further than this.
        LookForFaults();

        // The last thing the pass does to the hardware. It says that nothing hangs and that both pulses are known, and
        // never that the head is well, so without it the switch in the motors' supply opens.
        bool isWhole = angles.CameInTime && !stopping.IsCancellationRequested;
        if (!isWhole) return isJudged;

        // And a last look, for a stop that failed after an edge that couldn't be made or a pause just before it.
        EndWithAnEdge();
        LookForFaults();
        return isJudged;
    }

    /// <summary>
    /// Has every fault noted that is new, as this pass found it: these stalls, which are over once their motors are let
    /// go, and all that the head holds.
    /// </summary>
    private void LookForFaults(IReadOnlyList<HeadFault>? stalls = null) =>
        _faults.Look([.. stalls ?? [], .. _state.HeldFaults], _passBeganUtc);

    /// <summary>Keeps that nobody knows where the head stands any more, and lets go of both motors at once.</summary>
    private void LoseThePosition()
    {
        // Looked for before the stops, since one that hangs must still leave the fault behind.
        _state.LosePosition();
        LookForFaults();
        LetGoOfAHeadNobodyKnows();
    }

    /// <summary>Stops both motors while nobody knows where the head stands, or what one of their pulses does.</summary>
    private void LetGoOfAHeadNobodyKnows()
    {
        // In every such pass, not only the first: a head that stands nobody knows where must never be driven. Health's
        // first reason can't decide it, since a lockout is said first and leaves the other motor its hold.
        var lost = _state.LostPosition;
        bool isStopped = _state.IsStopped;
        if (lost is not null || !_state.Pulses.AreBothKnown) _pulses.StopBoth();

        // The caller hears of it only now, with both motors told to stop. On a head that was stopped it hears the stop
        // instead, once the loop has ended.
        if (lost is not null && !isStopped) _turn?.Fail(lost);
    }

    /// <summary>
    /// Makes the pass's one edge, unless a motor couldn't be stopped or the switch is being watched to open. An edge
    /// that can't be made is a fault of the head's, and both motors are let go.
    /// </summary>
    private void EndWithAnEdge()
    {
        // One look at the time for both, so whatever pause comes after it is part of the next gap.
        long now = _clock.GetTimestamp();
        if (HasStoodStillWithAPulse(now)) LoseThePosition();

        if (!_state.Pulses.AreBothKnown || _supply.HoldsEdgesBack || _supply.TryMakeEdge(now)) return;

        LetGoForTheSupply();
    }

    /// <summary>Keeps that the motors' supply isn't to be trusted, and lets go of both motors.</summary>
    private void LetGoForTheSupply()
    {
        // Kept and looked for before the stops, since one that hangs must still leave the fault. The caller is told
        // after.
        _state.KeepFailedSupply();
        LookForFaults();
        _pulses.StopBoth();
        _turn?.Trip(new HeadFault(PartReason.HardwareFault));
    }

    /// <summary>
    /// Whether the last edge is so long ago that the switch may have opened, with a motor still on its old pulse. The
    /// next edge would then give that motor its power back in the middle of a turn.
    /// </summary>
    private bool HasStoodStillWithAPulse(long now) => _supply.IsLate(now) && _state.Pulses.IsEitherDriving;

    /// <summary>Takes the turn that was asked for, once the one before it has ended.</summary>
    private void TakeWhatWasAsked()
    {
        if (_turn is { HasEnded: false }) return;

        _turn = Interlocked.Exchange(ref _asked, null);
        _turn?.Take();
    }

    /// <summary>
    /// Keeps what one pass's angles say of where the head stands, and says whether it stands steady, or has had all its
    /// time to. A pass whose angles don't count finds no position and loses none.
    /// </summary>
    private bool Judge(AngleReader.Answers angles)
    {
        if (!_supply.DoReadingsCount)
        {
            _run.StartAgain();
            return false;
        }

        if (_supply.IsFirstToCount) _run.AllowItsWholeTime();

        if (angles is { Pan: { } pan, Tilt: { } tilt })
        {
            _run.Count(new SteadyRun.Reading(pan, tilt));
        }
        else
        {
            _run.StartAgain();
            _state.LosePosition(angles.UnreadAxes);
        }

        if (_run.Settled is { } settled)
        {
            _state.Settle(settled.ToAim());
            return true;
        }

        // A head on its way isn't steady, and its turn has a bound of its own.
        if (_turn is { IsMoving: true } || !_run.IsOverdue) return false;

        _state.LosePosition();
        return true;
    }

    /// <summary>Waits for the period to end, and says no when the stop came instead.</summary>
    private bool WaitForTheNextPass(PeriodicTimer timer, CancellationToken stopping)
    {
        try
        {
            // A tick that is due already gives a wait that is over, so the loop is never at rest with a pass owed.
            var nextTick = timer.WaitForNextTickAsync(stopping).AsTask();
            Volatile.Write(ref _nextTick, nextTick);
            return nextTick.GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
