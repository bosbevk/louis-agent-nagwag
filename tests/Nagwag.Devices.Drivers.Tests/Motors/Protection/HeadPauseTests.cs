using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Tests.Clocks;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors.Protection;

/// <summary>
/// A program that stood still may have let the switch in the motors' supply open, and its next edge would close it on
/// an old pulse. So the head stops both motors first, also after an edge's own call or a look at the power that hung.
/// </summary>
public sealed class HeadPauseTests
{
    /// <summary>Longer than two edges may be apart, and too short for the pretend switch to open.</summary>
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(0.3);

    /// <summary>Where the program stands still.</summary>
    public enum Where
    {
        /// <summary>Between two passes.</summary>
        BetweenTwoPasses,

        /// <summary>In the edge's own call, before the edge is on the wire.</summary>
        BeforeTheEdge,

        /// <summary>In the edge's own call, with the edge on the wire already.</summary>
        AfterTheEdge
    }

    private HeadRig _rig = null!;
    private CancellationTokenSource _givingUp = null!;
    private List<(int Pan, int Tilt)> _stopsAtEachEdge = null!;
    private TaskCompletionSource _edgeMayGo = null!;
    private HungCall? _hung;
    private int _edgesBefore;

    /// <summary>A head that has started, with nothing asked of it yet.</summary>
    [SetUp]
    public async Task StartTheHead()
    {
        _rig = new HeadRig();
        _givingUp = new CancellationTokenSource();
        _stopsAtEachEdge = [];
        _edgeMayGo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await _rig.StartAsync();
    }

    /// <summary>Lets go of the head, and of a call that still hangs.</summary>
    [TearDown]
    public async Task LetTheHeadGo()
    {
        _edgeMayGo.TrySetResult();
        _hung?.LetGo();
        _hung = null;
        await _rig.DisposeAsync();
        _givingUp.Dispose();
    }

    /// <summary>
    /// After a pause in the middle of a turn, the next edge comes only once both motors were told to stop. The turn
    /// fails, and nothing turns the head again by itself.
    /// </summary>
    [Test]
    public async Task AnEdgeAfterALongGap_ComesOnlyOnceBothPulsesAreStopped([Values] Where where)
    {
        KeepTheStopsAtEachEdge(where is Where.BeforeTheEdge ? Once(Pause) : null);
        if (where is Where.AfterTheEdge) _rig.Switch.RunAfterEachEdge(Once(Pause));

        var turn = await _rig.BeginATurnAsync();
        if (where is Where.BetweenTwoPasses) _rig.Clock.Advance(Pause);

        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.PositionLost));
        Assert.That(_stopsAtEachEdge[0], Is.EqualTo((1, 1)), "at the edge of the pass that sent the first pulse");
        Assert.That(_stopsAtEachEdge[1], Is.EqualTo((2, 2)), "at the edge after the pause");

        await _rig.PassAsync(HeadRig.PassesToSettle + 1);
        await _rig.AssertHeadAndSupplyAsync(null, "once it stands steady again");
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
        Assert.That(_rig.Writes.Count(), Is.EqualTo(4), "the turn's own pulses alone");
    }

    /// <summary>
    /// A pause in the middle of a pass, here while the tilt is sent its first pulse, stops both motors before that
    /// pass's own edge.
    /// </summary>
    [Test]
    public async Task APauseInTheMiddleOfAPass_StopsBothPulsesBeforeThatPassesEdge()
    {
        KeepTheStopsAtEachEdge(null);
        _hung = _rig.Tilt.HangWrite();
        var turn = _rig.AimAsync(30, 10);
        var pass = _rig.PassAsync(1);
        await _hung.Reached.WaitAsync(HeadRig.Patience);

        _rig.Clock.Advance(Pause);
        _hung.LetGo();
        await pass;

        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.PositionLost));
        Assert.That(_stopsAtEachEdge[0], Is.EqualTo((2, 2)));
    }

    /// <summary>
    /// A head that is marked as stopped during such a pause lets go of both motors before that pass's edge too. The
    /// turn's caller hears that the head was stopped, and not that its position was lost.
    /// </summary>
    [Test]
    public async Task APauseAsTheHeadIsStopped_StopsBothPulsesBeforeTheEdge()
    {
        var pulsesAtEachEdge = new List<(PulseState Pan, PulseState Tilt)>();
        KeepTheStopsAtEachEdge(() => pulsesAtEachEdge.Add(_rig.Pulses));
        _hung = _rig.Tilt.HangWrite();
        var turn = _rig.AimAsync(30, 10);
        var pass = _rig.PassAsync(1);
        await _hung.Reached.WaitAsync(HeadRig.Patience);

        _rig.Driver.State.MarkStopped();
        _rig.Clock.Advance(Pause);
        _hung.LetGo();
        await pass;
        await _rig.Driver.StopAsync(CancellationToken.None).WaitAsync(HeadRig.Patience);

        Assert.That(_stopsAtEachEdge[0], Is.EqualTo((2, 2)), "at that pass's edge");
        Assert.That(pulsesAtEachEdge[0], Is.EqualTo((PulseState.Off, PulseState.Off)), "at that pass's edge");
        Assert.That(() => turn.WaitAsync(HeadRig.Patience), Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>
    /// A caller who gives up during the pause gets no hold after it, since a hold is a pulse too: the head sends no
    /// motor anything, and lets both go.
    /// </summary>
    [Test]
    public async Task ATurnGivenUpOnDuringAPause_IsSentNoOtherPulse()
    {
        var turn = await _rig.BeginATurnAsync(_givingUp.Token);
        await _rig.PassAsync(2);
        int writes = _rig.Writes.Count();

        await _givingUp.CancelAsync();
        _rig.Clock.Advance(Pause);
        await _rig.PassAsync(HeadRig.PassesToSettle + 2);

        Assert.That(_rig.Writes.Count(), Is.EqualTo(writes));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
        Assert.That(await HeadRig.ReasonOfAsync(turn), Is.EqualTo(PartReason.PositionLost));
    }

    /// <summary>
    /// A gap of exactly the longest two edges may be apart keeps a head that holds. One tick more, and both motors are
    /// let go.
    /// </summary>
    [Test]
    public async Task AGapOfExactlyTheLongest_KeepsTheHold([Values(0, 1)] int ticksMore)
    {
        Assert.That(await _rig.TurnAsync(30, 10), Is.Null);
        int ended = _rig.Driver.PassesEnded;

        _rig.Clock.Advance(HeadLimits.Provisional.LongestEdgeGap + TimeSpan.FromTicks(ticksMore));
        Assert.That(() => _rig.Driver.PassesEnded,
            Is.GreaterThan(ended).After(HeadRig.Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);
        await _rig.PassAsync(1);

        if (ticksMore == 0) _rig.AssertBothHold("after the longest gap");
        else Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
        Assert.That(_rig.Driver.State.CheckPosition().Reason,
            Is.EqualTo(ticksMore == 0 ? null : PartReason.PositionLost));
    }

    /// <summary>An edge whose call takes a tenth of a second is slow and no pause, so the turn lands.</summary>
    [Test]
    public async Task AnEdgeWhoseCallIsSlow_LetsTheTurnLand()
    {
        _rig.Switch.RunAfterEachEdge(Once(TimeSpan.FromSeconds(0.1)));

        Assert.That(await _rig.TurnAsync(30, 10), Is.Null);
        _rig.AssertBothHold("once it landed");
    }

    /// <summary>
    /// An edge's call that hangs gets no motor stopped, so the switch opens by itself, health hears of it and the
    /// turn's caller isn't kept. Once the call comes back, both motors are told to stop before any other edge.
    /// </summary>
    [Test]
    public async Task AHeartbeatCallThatHangs_LeavesTheMotorsToTheSwitch()
    {
        long askedAt = _rig.Clock.GetTimestamp();
        var turn = await BeginATurnIntoAHeldEdgeAsync();

        // The last edge came just before the turn was asked for, and the held pass began one period after it.
        await TheSwitchOpensAsync(askedAt, 600);
        await TheHeadIsLostWithNothingDoneAsync(askedAt, turn);

        // The held pass ends, and one more, since the loop's timer has kept one tick.
        int ended = _rig.Driver.PassesEnded;
        _edgeMayGo.SetResult();
        Assert.That(() => _rig.Driver.PassesEnded,
            Is.EqualTo(ended + 2).After(HeadRig.Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);
        Assert.That(_stopsAtEachEdge, Is.EqualTo(new[] { (1, 1), (2, 2) }), "at the held edge, and at the next");

        await _rig.PassAsync(HeadRig.PassesToSettle + 10);
        Assert.That(_rig.Writes.Count(), Is.EqualTo(4), "the turn's own pulses alone");
        Assert.That(ReasonInHealth(), Is.Null, "once it stands steady again");
        Assert.That(await _rig.TurnAsync(0, 0), Is.Null, "the next aim");
    }

    /// <summary>
    /// A look at the motors' power that hangs leaves them to the switch just the same, since no pass goes on without
    /// it. Once it comes back, both motors are told to stop before any other edge.
    /// </summary>
    [Test]
    public async Task AHeartbeatCallThatHangs_LeavesTheMotorsToTheSwitch_WhenItIsTheLookAtThePower()
    {
        long askedAt = _rig.Clock.GetTimestamp();
        var turn = await _rig.BeginATurnAsync();
        _edgesBefore = _rig.Switch.Edges;
        KeepTheStopsAtEachEdge(null);

        _hung = _rig.Switch.HangLook();
        _rig.Clock.Advance(HeadLimits.Provisional.LoopPeriod);
        await _hung.Reached.WaitAsync(HeadRig.Patience);

        // The last edge is that of the pass before, which began one period after the turn was asked for.
        await TheSwitchOpensAsync(askedAt, 650);
        await TheHeadIsLostWithNothingDoneAsync(askedAt, turn);

        int ended = _rig.Driver.PassesEnded;
        _hung.LetGo();
        Assert.That(() => _rig.Driver.PassesEnded,
            Is.EqualTo(ended + 2).After(HeadRig.Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);
        Assert.That(_stopsAtEachEdge[0].Pan, Is.GreaterThan(1), "the pan, by the first edge after it");
        Assert.That(_stopsAtEachEdge[0].Tilt, Is.GreaterThan(1), "the tilt, by the first edge after it");

        await _rig.PassAsync(HeadRig.PassesFromPowerToSteady + 10);
        Assert.That(_rig.Writes.Count(), Is.EqualTo(4), "the turn's own pulses alone");
        await _rig.AssertHeadAndSupplyAsync(null, "once it stands steady again");
        Assert.That(await _rig.TurnAsync(0, 0), Is.Null, "the next aim");
    }

    /// <summary>
    /// The head's stop doesn't wait for an edge's call that hangs for longer than its caller does. Once the call comes
    /// back, its edge is the last, and both motors are let go.
    /// </summary>
    [Test]
    public async Task AHeartbeatCallThatHangs_LeavesTheMotorsToTheSwitch_WhenTheHeadIsStopped()
    {
        var turn = await BeginATurnIntoAHeldEdgeAsync();

        var stop = Task.Run(() => _rig.Driver.StopAsync(_givingUp.Token));
        await HeadRig.StaysOpenAsync(stop, "before its token ends");
        await _givingUp.CancelAsync();
        Assert.That(() => stop.WaitAsync(HeadRig.Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(() => Task.Run(() => _rig.Driver.DisposeAsync().AsTask()).WaitAsync(HeadRig.Patience),
            Throws.Nothing);
        Assert.That(ReasonInHealth(), Is.EqualTo(PartReason.ProtectionLockout));
        AssertNothingWasDone("with the call still in");

        _edgeMayGo.SetResult();
        Assert.That(() => turn.WaitAsync(HeadRig.Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(() => _rig.Driver.StopAsync(CancellationToken.None).WaitAsync(HeadRig.Patience), Throws.Nothing);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
        Assert.That(_stopsAtEachEdge, Is.EqualTo(new[] { (1, 1) }), "at the held edge, the last one");
        Assert.That(_rig.Switch.Edges, Is.EqualTo(_edgesBefore + 1));
    }

    /// <summary>The same call let go at once is no standstill: the turn lands, and each pass has one edge.</summary>
    [Test]
    public async Task AHeartbeatCallLetGoAtOnce_LetsTheTurnLand()
    {
        var turn = await BeginATurnIntoAHeldEdgeAsync();
        int ended = _rig.Driver.PassesEnded;

        _edgeMayGo.SetResult();
        Assert.That(() => _rig.Driver.PassesEnded,
            Is.EqualTo(ended + 1).After(HeadRig.Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);
        Assert.That(_rig.Switch.Edges, Is.EqualTo(_edgesBefore + 1), "the held edge, counted once");

        Assert.That(await _rig.FinishTurnAsync(turn), Is.Null);
        _rig.AssertBothHold("once it landed");
        Assert.That(_rig.Switch.Edges, Is.EqualTo(_rig.EdgesOwed));
    }

    /// <summary>
    /// A board whose time of day is put an hour ahead, in the middle of a turn and once more in a hold, notices nothing
    /// of it. Only the turn's note carries the new time.
    /// </summary>
    [Test]
    public async Task AClockPutForwardAnHour_TripsNoBound()
    {
        var clock = new SteppedClock();
        await using var rig = new HeadRig(clock: clock);
        await rig.StartAsync();

        var turn = await rig.BeginATurnAsync();
        clock.Jump(TimeSpan.FromHours(1));
        Assert.That(await rig.FinishTurnAsync(turn), Is.Null);
        Assert.That(rig.Journal.WaitForTurns(1).Single().EndedUtc,
            Is.EqualTo(clock.GetUtcNow()).Within(1).Seconds);
        AssertItGoesOn("after the turn");

        clock.Jump(TimeSpan.FromHours(1));
        await rig.PassAsync(10);
        AssertItGoesOn("in the hold");
        await rig.AssertHeadAndSupplyAsync(null, "in the hold");
        return;

        void AssertItGoesOn(string when)
        {
            rig.AssertBothHold(when);
            Assert.That(rig.Switch.Edges, Is.EqualTo(rig.EdgesOwed), when);
        }
    }

    /// <summary>
    /// Asks for a turn to pan 30 and tilt 10, and gives the call once the pass that sent both motors there is held in
    /// its edge's own call. No other edge is held.
    /// </summary>
    private async Task<Task> BeginATurnIntoAHeldEdgeAsync()
    {
        var edgeIsIn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        KeepTheStopsAtEachEdge(() =>
        {
            // Only the first call gets to say that it is in.
            if (edgeIsIn.TrySetResult()) _edgeMayGo.Task.Wait();
        });

        _edgesBefore = _rig.Switch.Edges;
        var turn = _rig.AimAsync(30, 10);
        _rig.Clock.Advance(HeadLimits.Provisional.LoopPeriod);
        await edgeIsIn.Task.WaitAsync(HeadRig.Patience);
        AssertNothingWasDone("as the call began");

        return turn;
    }

    /// <summary>
    /// Holds that the switch opens this many milliseconds after the turn was asked for, and not a period earlier.
    /// </summary>
    private async Task TheSwitchOpensAsync(long askedAt, int milliseconds)
    {
        await LetTimeGoByUntilAsync(askedAt, milliseconds - 50);
        Assert.That(_rig.Switch.IsClosed, Is.True, "just before the switch opens");
        await LetTimeGoByUntilAsync(askedAt, milliseconds);
        Assert.That(_rig.Switch.IsClosed, Is.False, "once it has opened");
    }

    /// <summary>
    /// Holds what a pass that hangs leaves to others: health says a second after the last angles were read that nobody
    /// knows where the head stands, and the turn's caller hears it at the turn's own time.
    /// </summary>
    // The last angles were read one period after the turn was asked for.
    private async Task TheHeadIsLostWithNothingDoneAsync(long askedAt, Task turn)
    {
        await LetTimeGoByUntilAsync(askedAt, 1050);
        Assert.That(ReasonInHealth(), Is.Null, "a second after the last reads");
        await LetTimeGoByUntilAsync(askedAt, 1100);
        Assert.That(ReasonInHealth(), Is.EqualTo(PartReason.PositionLost), "a period later");
        Assert.That(await _rig.ReasonOfAimAsync(10, 0), Is.EqualTo(PartReason.PositionLost), "a new aim");

        await LetTimeGoByUntilAsync(askedAt, 4450);
        await HeadRig.StaysOpenAsync(turn, "a period before its own clock is up");
        await LetTimeGoByUntilAsync(askedAt, 4500);
        Assert.That(await HeadRig.ReasonOfAsync(turn), Is.EqualTo(PartReason.PositionLost));
        AssertNothingWasDone("with the call still in");
    }

    /// <summary>
    /// Lets the time since the turn was asked for come to this, a period at a time. The loop gets a moment after each,
    /// in which one that isn't held would make its edge.
    /// </summary>
    private async Task LetTimeGoByUntilAsync(long askedAt, int milliseconds)
    {
        while (_rig.Clock.GetElapsedTime(askedAt) < TimeSpan.FromMilliseconds(milliseconds))
        {
            _rig.Clock.Advance(HeadLimits.Provisional.LoopPeriod);
            await Task.Delay(1);
            AssertNothingWasDone($"on the way to {milliseconds} ms");
        }
    }

    /// <summary>
    /// Holds that no edge came since the turn was asked for, and that both motors still have the turn's pulses and were
    /// told nothing more.
    /// </summary>
    private void AssertNothingWasDone(string when)
    {
        Assert.That(_rig.Switch.Edges, Is.EqualTo(_edgesBefore), when);
        _rig.AssertBothHold(when);
        Assert.That(new[] { _rig.Pan.Pulse, _rig.Tilt.Pulse }, Has.None.Null, when);
        Assert.That(_rig.Writes.Count(), Is.EqualTo(4), when);
    }

    /// <summary>What health holds against the head now, or none.</summary>
    private PartReason? ReasonInHealth() => _rig.Driver.State.CheckPosition().Reason;

    /// <summary>
    /// Keeps, at each edge from now on, how often both motors were told to stop before it came, then runs this.
    /// </summary>
    private void KeepTheStopsAtEachEdge(Action? then) => _rig.Switch.RunBeforeEachEdge(() =>
    {
        _stopsAtEachEdge.Add(_rig.Stops);
        then?.Invoke();
    });

    /// <summary>Moves the clock on by this much the first time it runs, and never again.</summary>
    private Action Once(TimeSpan by)
    {
        bool isDone = false;
        return () =>
        {
            if (!isDone) _rig.Clock.Advance(by);
            isDone = true;
        };
    }
}
