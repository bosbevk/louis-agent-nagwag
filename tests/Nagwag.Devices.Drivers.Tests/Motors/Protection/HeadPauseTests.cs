using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Tests.Clocks;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors.Protection;

/// <summary>
/// A program that stood still may have let the switch in the motors' supply open, and its next edge would close it on
/// an old pulse. So the head stops both motors first. A clock that is only put right is no such pause.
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
    private HungCall? _hung;

    /// <summary>A head that has started, with nothing asked of it yet.</summary>
    [SetUp]
    public async Task StartTheHead()
    {
        _rig = new HeadRig();
        _givingUp = new CancellationTokenSource();
        _stopsAtEachEdge = [];
        await _rig.StartAsync();
    }

    /// <summary>Lets go of the head, and of a call that still hangs.</summary>
    [TearDown]
    public async Task LetTheHeadGo()
    {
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
        Assert.That(rig.Journal.Notes.Single().EndedUtc, Is.EqualTo(clock.GetUtcNow()).Within(1).Seconds);
        AssertItGoesOn("after the turn");

        clock.Jump(TimeSpan.FromHours(1));
        await rig.PassAsync(10);
        AssertItGoesOn("in the hold");
        await rig.AssertHeadAndSupplyAsync(null, "in the hold");
        return;

        void AssertItGoesOn(string when)
        {
            rig.AssertBothHold(when);
            Assert.That(rig.Switch.Edges, Is.EqualTo(rig.Driver.PassesEnded), when);
        }
    }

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
