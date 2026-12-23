using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Drivers.Tests.Motors.Hardware;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors.Loop;

/// <summary>
/// The head's loop keeps the switch in the motors' supply closed by one edge for each pass it completes. It makes none
/// while a read hangs or a motor couldn't be stopped, and an edge that fails takes the head down.
/// </summary>
public sealed class HeartbeatTests
{
    /// <summary>How many passes after the last one that made its edge the pretend switch opens.</summary>
    private static readonly int PassesToAnOpenSwitch =
        (int)(HeadRig.SwitchOpensAfter / HeadLimits.Provisional.LoopPeriod);

    /// <summary>What can be wrong with an angle that was read in time.</summary>
    private static readonly TestCaseData<Action<PretendServo>>[] Refusals =
    [
        new(servo => servo.StickWireAt(3.41)) { TestName = "{m}(out of range)" },
        new(servo => servo.FailReads()) { TestName = "{m}(unreadable)" },
        new(servo => servo.Wander(2)) { TestName = "{m}(not settled in time)" }
    ];

    /// <summary>What can go wrong with the pan, one for each way that gets it stopped.</summary>
    public enum Fault
    {
        /// <summary>It takes no more pulses, and the next aim sends it one.</summary>
        FailedWrite,

        /// <summary>It stands still far from its pulse.</summary>
        Stall,

        /// <summary>The same, and one stall is one too many.</summary>
        StallTooMany,

        /// <summary>Its probe says it is too warm.</summary>
        TooWarm,

        /// <summary>Its probe says nothing.</summary>
        UnreadProbe,

        /// <summary>Its angle can't be read.</summary>
        UnreadAngle,

        /// <summary>Its wire says an angle it can't have.</summary>
        AngleOutOfRange,

        /// <summary>Its readings never agree.</summary>
        NeverSettles,

        /// <summary>The caller gives up, and it can't be sent the pulse that would hold it.</summary>
        FailedHold,

        /// <summary>The motors' power is gone for one pass.</summary>
        NoPower
    }

    private HeadRig _rig = null!;
    private CancellationTokenSource _givingUp = null!;
    private HungCall? _hung;

    /// <summary>A head at rest, with a driver that hasn't started.</summary>
    [SetUp]
    public void FitTheHead()
    {
        _rig = new HeadRig();
        _givingUp = new CancellationTokenSource();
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
    /// Once the start has checked the switch, every pass makes one edge, a loop's period after the one before. A probe
    /// that takes 750 ms, or never answers, changes nothing about that.
    /// </summary>
    [Test]
    public async Task EachCompletePass_MakesOneEdge_HoweverSlowAProbeIs([Values] bool answers)
    {
        await _rig.StartAsync();
        AssertAnEdgeForEachPass("after the start");

        // From here, since the start itself held the edges back until the switch was open.
        long lastEdgeAt = _rig.Clock.GetTimestamp();
        var gaps = new List<TimeSpan>();
        _rig.Switch.RunBeforeEachEdge(() =>
        {
            gaps.Add(_rig.Clock.GetElapsedTime(lastEdgeAt));
            lastEdgeAt = _rig.Clock.GetTimestamp();
        });

        _hung = _rig.PanProbe.HangRead();
        await PassUntilAsync(() => _rig.PanProbe.IsHanging);
        await _rig.PassAsync(answers ? 15 : HeadRig.PassesToTheStaleAge);
        if (answers) await _rig.AnswerAsync(_hung);

        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(answers ? null : PartReason.NoResponse));
        AssertAnEdgeForEachPass("after the slow read");
        Assert.That(gaps, Is.Not.Empty.And.All.EqualTo(HeadLimits.Provisional.LoopPeriod));
    }

    /// <summary>
    /// A pass makes its edge only after all it tells a motor, so none comes while a motor's call still hangs.
    /// </summary>
    [Test]
    public async Task AnEdge_IsThePassesLastAct()
    {
        await _rig.StartAsync();
        int edges = _rig.Switch.Edges;
        var pass = await PassIntoAHungPulseAsync();
        Assert.That(_rig.Switch.Edges, Is.EqualTo(edges), "with the call still in");

        _hung!.LetGo();
        await pass;
        Assert.That(_rig.Switch.Edges, Is.EqualTo(edges + 1), "once it came back");
    }

    /// <summary>
    /// The head's stop, given in the middle of a pass, ends the heartbeat there: that pass makes no edge, and neither
    /// does the loop as it goes.
    /// </summary>
    [Test]
    public async Task ThePassTheHeadsStopComesIn_MakesNoEdge()
    {
        await _rig.StartAsync();
        int edges = _rig.Switch.Edges;
        var pass = await PassIntoAHungPulseAsync();

        var stop = _rig.Driver.StopAsync(CancellationToken.None);
        _hung!.LetGo();
        await pass;
        await stop.WaitAsync(HeadRig.Patience);

        Assert.That(_rig.Switch.Edges, Is.EqualTo(edges).And.Positive);
    }

    /// <summary>
    /// A journal that never comes back from the note of a turn holds up nobody. That turn's call has ended, each pass
    /// still makes its edge, the next aim lands and the head can be stopped.
    /// </summary>
    [Test]
    public async Task AJournalThatHangs_HoldsUpNoEdge()
    {
        await _rig.StartAsync();
        _rig.Journal.WaitForStarts(1);
        using var held = _rig.Journal.HoldTheNext();
        Assert.That(await _rig.TurnAsync(30, 10), Is.Null, "the turn whose note is held");
        _rig.Journal.WaitForTurns(1);

        await _rig.PassAsync(10);
        AssertAnEdgeForEachPass("with the note held");
        _rig.AssertBothHold("with the note held");

        Assert.That(await _rig.TurnAsync(-30, -10), Is.Null, "the next aim");
        await AssertItStopsAsync();
        held.Set();
    }

    /// <summary>
    /// The same with the note of a stall in a hold: its motor is let go in the pass that finds it, and the edges go on.
    /// A fault found meanwhile is noted with the time it was found, not with the time its note was written.
    /// </summary>
    [Test]
    public async Task AJournalThatHangs_OnAFaultInAHold_HoldsUpNoEdge([Values] bool comesBack)
    {
        await HoldAsync();
        _rig.Journal.WaitForNotes(2);
        _hung = _rig.TiltProbe.HangRead();
        await _rig.NextRoundAsync();
        _rig.TiltProbe.Show(55);

        using var held = _rig.Journal.HoldTheNext();
        _rig.Pan.TurnByHandTo(20);
        await _rig.PassAsync(HeadRig.PassesToAStall + 1);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)), "in the pass that found the stall");
        _rig.Journal.WaitForNotes(3);

        await _rig.AnswerAsync(_hung);
        var foundAt = _rig.Clock.GetUtcNow();
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)), "in the pass that found the heat");
        await _rig.PassAsync(9);
        AssertAnEdgeForEachPass("with the note held");
        if (!comesBack)
        {
            await AssertItStopsAsync();
            held.Set();
            return;
        }

        held.Set();
        var warm = _rig.Journal.WaitForNotes(4)[3];
        Assert.That((warm.Reason, warm.Axis), Is.EqualTo((PartReason.Overheated, AimAxis.Tilt)));
        Assert.That(warm.EndedUtc, Is.EqualTo(foundAt));
    }

    /// <summary>Holds that the head's stop ends well before its own token ends.</summary>
    private async Task AssertItStopsAsync()
    {
        using var limit = new CancellationTokenSource(HeadRig.Patience);
        Assert.That(await HeadRig.ReasonOfAsync(_rig.Driver.StopAsync(limit.Token)), Is.Null, "the head's stop");
    }

    /// <summary>
    /// A pass whose reading is refused, or that gives up on a head that won't settle, is a whole pass all the same. It
    /// makes its edge, but only once both motors were told to stop.
    /// </summary>
    [TestCaseSource(nameof(Refusals))]
    public async Task APassThatRefusesItsReading_StillMakesItsEdge_OnceItsStopsAreMade(Action<PretendServo> goWrong)
    {
        await HoldAsync();
        goWrong(_rig.Pan);
        _hung = _rig.Tilt.HangWrite();

        var passes = PassUntilAsync(() => _rig.Pulses is (PulseState.Off, PulseState.Off));
        await _hung.Reached.WaitAsync(HeadRig.Patience);
        AssertAnEdgeForEachPass("with a stop still in");

        _hung.LetGo();
        await passes;
        AssertAnEdgeForEachPass("once both were made");
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.PositionLost));

        await _rig.PassAsync(3);
        AssertAnEdgeForEachPass("in the passes after it");
    }

    /// <summary>
    /// A read of an angle that never comes back loses the position at its deadline, and both motors are let go. No pass
    /// makes an edge until that read has come back.
    /// </summary>
    [Test]
    public async Task AnAngleReadThatNeverReturns_LosesThePosition_StopsBothPulses_AndMakesNoEdge(
        [Values] AimAxis axis)
    {
        await HoldAsync();
        int edges = _rig.Switch.Edges;
        _hung = _rig.MotorOf(axis).HangRead();

        for (int pass = 1; pass <= 4; pass++)
        {
            await _rig.PassWithAReadHungAsync();
            Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.PositionLost));
            Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
            Assert.That(_rig.Switch.Edges, Is.EqualTo(edges).And.Positive, $"in pass {pass}");
        }

        // The first of these may still be the last pass that gave up on it.
        _hung.LetGo();
        await _rig.PassAsync(4);
        Assert.That(_rig.Switch.Edges, Is.GreaterThanOrEqualTo(edges + 3), "once it came back");
    }

    /// <summary>
    /// Whatever a motor had to be stopped for, a stop that fails ends the heartbeat in that very pass, and the switch
    /// opens. The edges come back only once the motor could be stopped. Health never calls that a lost position, since
    /// only a new driver ends it.
    /// </summary>
    [Test]
    public async Task AStopThatCantBeMade_EndsTheHeartbeat([Values] Fault fault)
    {
        await StartForAsync(fault);

        _rig.Pan.FailWrites();
        Strike(fault);
        await PassUntilAsync(() => _rig.Pulses.Pan is PulseState.Unknown, PassesToShow(fault));
        int edges = _rig.Switch.Edges;
        Assert.That(edges, Is.EqualTo(_rig.EdgesOwed - 1), "in every pass but that one");

        // A switch that was stuck open is closed again, so only the edges that don't come can open it.
        _rig.Switch.Mend();
        await PassNeverCalledLostAsync(PassesToAnOpenSwitch);
        Assert.That(_rig.Switch.Edges, Is.EqualTo(edges));
        Assert.That(_rig.Switch.IsClosed, Is.False);

        _rig.Pan.Mend();
        await PassNeverCalledLostAsync(3);
        Assert.That(_rig.Switch.Edges, Is.EqualTo(edges + 3), "once it could be stopped");
    }

    /// <summary>Lets this many passes go by, and holds after each that health names something worse.</summary>
    private async Task PassNeverCalledLostAsync(int passes)
    {
        for (int pass = 1; pass <= passes; pass++)
        {
            await _rig.PassAsync(1);
            var reason = _rig.Driver.State.CheckPosition().Reason;
            Assert.That(reason, Is.Not.Null.And.Not.EqualTo(PartReason.PositionLost), $"in pass {pass}");
        }
    }

    /// <summary>
    /// The same faults with a motor that can be stopped are held against the head, and the edges go on: the heartbeat
    /// says that the pulses are known, never that the head is well.
    /// </summary>
    [TestCase(Fault.FailedWrite, PartReason.HardwareFault)]
    [TestCase(Fault.Stall, null)]
    [TestCase(Fault.StallTooMany, PartReason.ProtectionLockout)]
    [TestCase(Fault.TooWarm, PartReason.Overheated)]
    [TestCase(Fault.UnreadProbe, PartReason.NoResponse)]
    [TestCase(Fault.UnreadAngle, PartReason.PositionLost)]
    [TestCase(Fault.AngleOutOfRange, PartReason.PositionLost)]
    [TestCase(Fault.NeverSettles, PartReason.PositionLost)]
    [TestCase(Fault.FailedHold, PartReason.HardwareFault)]
    [TestCase(Fault.NoPower, null)]
    public async Task AFaultWhoseStopIsMade_KeepsTheHeartbeat(Fault fault, PartReason? held)
    {
        await StartForAsync(fault);

        Strike(fault);
        await PassUntilAsync(() => _rig.Pulses.Pan is PulseState.Off);
        _rig.Switch.Mend();
        await _rig.PassAsync(PassesToAnOpenSwitch);

        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(held));
        AssertAnEdgeForEachPass("with the fault held");
        Assert.That(_rig.Switch.IsClosed, Is.True);
    }

    /// <summary>
    /// An edge that can't be made in the middle of a turn stops both motors in that very pass, and fails the turn. The
    /// head and the supply stay down for it, though every edge after it works.
    /// </summary>
    [Test]
    public async Task AHeartbeatLineThatThrows_IsAHeldFault_AndStopsBothPulses()
    {
        await _rig.StartAsync();
        await _rig.AssertHeadAndSupplyAsync(null, "with a line that works");
        var turn = await _rig.BeginATurnAsync();
        int edges = _rig.Switch.Edges;

        _rig.Switch.FailTheNextEdge();
        await _rig.PassAsync(1);
        Assert.That(_rig.Switch.Edges, Is.EqualTo(edges), "in the pass whose edge failed");
        Assert.That(_rig.Stops, Is.EqualTo((2, 2)));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
        await _rig.AssertHeadAndSupplyAsync(PartReason.HardwareFault, "in that same pass");

        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.HardwareFault));
        var note = _rig.Journal.WaitForTurns(1).Single();
        Assert.That(note.Finding, Is.EqualTo(HeadFinding.TurnFaulted));
        Assert.That(note.Pan.SettledDegrees, Is.Not.Null, "where the pan came to stand");
        Assert.That(note.Tilt.SettledDegrees, Is.Not.Null, "where the tilt came to stand");

        edges = _rig.Switch.Edges;
        await _rig.PassAsync(10);
        Assert.That(_rig.Switch.Edges, Is.EqualTo(edges + 10), "once the line works again");
        await _rig.AssertHeadAndSupplyAsync(PartReason.HardwareFault, "ten good edges later");
        Assert.That(await _rig.ReasonOfAimAsync(0, 0), Is.EqualTo(PartReason.HardwareFault));
        Assert.That((_rig.Stops, _rig.Writes.Count()), Is.EqualTo(((2, 2), 4)));
    }

    /// <summary>
    /// The fault is kept before the motors are told to stop, so it is there though that stop hangs. The turn's caller
    /// hears of it only once both motors were stopped, and no motor gets a pulse for it.
    /// </summary>
    [Test]
    public async Task AHeartbeatLineThatThrows_IsAHeldFault_ThoughTheStopAfterItHangs()
    {
        await _rig.StartAsync();
        var turn = await _rig.BeginATurnAsync();

        _rig.Switch.FailTheNextEdge();
        _hung = _rig.Pan.HangWrite();
        var pass = _rig.PassAsync(1);
        await _hung.Reached.WaitAsync(HeadRig.Patience);
        await _rig.AssertHeadAndSupplyAsync(PartReason.HardwareFault, "with the stop still in");
        await HeadRig.StaysOpenAsync(turn, "with the stop still in");

        _hung.LetGo();
        await pass;
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)), "once it came back");
        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.HardwareFault));
        Assert.That(_rig.Writes.Count(), Is.EqualTo(4), "the turn's own pulses alone");
    }

    /// <summary>Starts the head and turns it to pan 30 and tilt 10, where both motors then hold it.</summary>
    private async Task HoldAsync()
    {
        await _rig.StartAsync();
        Assert.That(await _rig.TurnAsync(30, 10), Is.Null);
    }

    /// <summary>
    /// Starts a head that this fault can befall. It holds, with no turn whose own hold could fail and hide a wrong
    /// stop, unless the fault is its caller's giving up.
    /// </summary>
    private async Task StartForAsync(Fault fault)
    {
        if (fault is Fault.StallTooMany)
        {
            await _rig.DisposeAsync();
            _rig = new HeadRig(limits: HeadSamples.Limits(stallsToLockout: 1));
        }

        await _rig.StartAsync();
        var turn = await _rig.BeginATurnAsync(_givingUp.Token);
        if (fault is not Fault.FailedHold) await _rig.FinishTurnAsync(turn);
    }

    /// <summary>Makes this go wrong with the pan now.</summary>
    private void Strike(Fault fault)
    {
        switch (fault)
        {
            case Fault.FailedWrite:
                _rig.Pan.FailPulses();
                _ = _rig.AimAsync(0, 0);
                break;
            case Fault.Stall or Fault.StallTooMany:
                _rig.Pan.TurnByHandTo(20);
                break;
            case Fault.TooWarm:
                _rig.PanProbe.Show(45);
                break;
            case Fault.UnreadProbe:
                _rig.PanProbe.Refuse(TemperatureFault.LineDead);
                break;
            case Fault.UnreadAngle:
                _rig.Pan.FailReads();
                break;
            case Fault.AngleOutOfRange:
                _rig.Pan.StickWireAt(3.41);
                break;
            case Fault.NeverSettles:
                _rig.Pan.Wander(2);
                break;
            case Fault.FailedHold:
                _rig.Pan.FailPulses();
                _givingUp.Cancel();
                break;
            case Fault.NoPower:
                _rig.Switch.StickOpen();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(fault), fault, null);
        }
    }

    /// <summary>
    /// Asks for a turn whose first pulse to the tilt hangs, and gives the pass that is held in it.
    /// </summary>
    private async Task<Task> PassIntoAHungPulseAsync()
    {
        _hung = _rig.Tilt.HangWrite();
        _ = _rig.AimAsync(30, 10);

        var pass = _rig.PassAsync(1);
        await _hung.Reached.WaitAsync(HeadRig.Patience);
        return pass;
    }

    /// <summary>
    /// How many passes this fault may take to show. One that shows in the next pass gets no more, or the stall watch
    /// would find the motor off its pulse later on and stop it for that.
    /// </summary>
    private static int PassesToShow(Fault fault) =>
        fault is Fault.FailedWrite or Fault.FailedHold or Fault.UnreadAngle or Fault.AngleOutOfRange or Fault.NoPower
            ? 1
            : HeadRig.PassesToTheStaleAge;

    /// <summary>Lets passes go by until this is so, for this many or else as long as the slowest fault takes.</summary>
    private async Task PassUntilAsync(Func<bool> isSo, int? within = null)
    {
        for (int pass = 0; pass < (within ?? HeadRig.PassesToTheStaleAge) && !isSo(); pass++)
        {
            await _rig.PassAsync(1);

            // What a call does with its turn's end comes a moment after the pass.
            await Task.Delay(1);
        }

        Assert.That(isSo(), Is.True, "It never came to that.");
    }

    /// <summary>Holds that each pass so far made one edge, but for those that watched the switch open.</summary>
    private void AssertAnEdgeForEachPass(string when) =>
        Assert.That(_rig.Switch.Edges, Is.EqualTo(_rig.EdgesOwed).And.Positive, when);
}
