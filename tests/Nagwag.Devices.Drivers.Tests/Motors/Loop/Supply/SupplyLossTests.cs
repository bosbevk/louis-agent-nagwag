using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors.Loop.Supply;

/// <summary>
/// While the head runs, power that is seen gone lets go of both motors at once, and nothing turns when it comes back.
/// A switch that doesn't give the power with the edges, or doesn't take it away without them, is a fault that stays.
/// </summary>
public sealed class SupplyLossTests
{
    private static readonly HeadLimits Limits = HeadLimits.Provisional;

    /// <summary>How many passes the switch has to close, or to open.</summary>
    private static readonly int PassesToClose = (int)(Limits.SupplyCloseTime / Limits.LoopPeriod);

    private static readonly int PassesToOpen = (int)(Limits.SupplyOpenTime / Limits.LoopPeriod);

    /// <summary>What the head does as its power goes.</summary>
    public enum Doing
    {
        /// <summary>Both motors were just sent to pan 30 and tilt 10.</summary>
        Turning,

        /// <summary>Both motors hold it there.</summary>
        Holding
    }

    /// <summary>What gives the switch its whole time to close again.</summary>
    public enum Break
    {
        /// <summary>A few passes make no edge, since a motor can't be stopped.</summary>
        NoEdges,

        /// <summary>The program stands still between two passes.</summary>
        PauseBetweenTwoPasses,

        /// <summary>The program stands still in the middle of a pass, which still makes its edge.</summary>
        PauseInsideAPass
    }

    private HeadRig _rig = null!;
    private HungCall? _hung;

    /// <summary>A head at rest, with a driver that hasn't started.</summary>
    [SetUp]
    public void FitTheHead() => _rig = new HeadRig();

    /// <summary>Lets go of a call that still hangs, and of the head.</summary>
    [TearDown]
    public async Task LetTheHeadGo()
    {
        _hung?.LetGo();
        _hung = null;
        await _rig.DisposeAsync();
    }

    /// <summary>
    /// Power that one pass finds gone loses the position and both pulses in that pass, and that is no fault of the
    /// switch. Once it is back the head finds itself where it stands, and only the next aim turns it, from there.
    /// </summary>
    [Test]
    public async Task AShortLossOfPower_StopsBothPulses_AndTurnsNothingWhenItReturns([Values] Doing doing)
    {
        var turn = await StartAsync(doing);
        await LoseThePowerAsync(doing, turn);

        _rig.Switch.Mend();
        await AssertNothingTurnsAsync(supply: null);
        await _rig.AssertHeadAndSupplyAsync(null, "once it stood steady with its power");

        int writes = _rig.Pan.Writes.Count;
        var fromWhereItStands = Limits.PanCalibration.PulseAt(_rig.Pan.Degrees);
        Assert.That(await _rig.TurnAsync(0, 0), Is.Null, "the next aim");
        Assert.That(_rig.Pan.Writes[writes].Microseconds, Is.EqualTo(fromWhereItStands.Microseconds).Within(0.01));
    }

    /// <summary>
    /// The motors are let go before the pass reads any angle, so power that comes back while a slow wire is read finds
    /// no pulse on.
    /// </summary>
    [Test]
    public async Task PowerThatIsGone_StopsBothPulses_BeforeAnAngleIsRead()
    {
        await StartAsync(Doing.Holding);
        _rig.Switch.StickOpen();
        _hung = _rig.Pan.HangRead();

        var pass = _rig.PassAsync(1);
        await _hung.Reached.WaitAsync(HeadRig.Patience);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)), "with the first read still in");

        _hung.LetGo();
        await pass;
    }

    /// <summary>
    /// Power that stays away longer than the switch may take to close is a fault that outlives it. Putting the plug
    /// back turns nothing, and only a new driver brings the head up again.
    /// </summary>
    [Test]
    public async Task ThePlugPulledAndPutBack_TurnsNothing([Values] Doing doing)
    {
        var turn = await StartAsync(doing);
        await LoseThePowerAsync(doing, turn);

        await _rig.PassAsync(PassesToClose - 2);
        Assert.That(ReasonOfSupply(), Is.Null, "one pass before the switch's time is up");
        await _rig.PassAsync(2);
        await _rig.AssertHeadAndSupplyAsync(PartReason.HardwareFault, "one pass after it, with the power still gone",
            beside: PartReason.PositionLost);

        _rig.Switch.Mend();
        await AssertNothingTurnsAsync(supply: PartReason.HardwareFault);
        await _rig.AssertHeadAndSupplyAsync(PartReason.HardwareFault, "with the power back");
        Assert.That(await _rig.ReasonOfAimAsync(0, 0), Is.EqualTo(PartReason.HardwareFault));

        await _rig.Driver.StopAsync(CancellationToken.None).WaitAsync(HeadRig.Patience);
        await using var next = _rig.DriverOn(_rig.Clock);
        Assert.That(await _rig.FinishAsync(next.QualifyAsync(CancellationToken.None)), Is.Null, "a new driver");
    }

    /// <summary>
    /// The switch is watched from the moment its check has passed, while the start still waits for a steady head. Power
    /// that is gone for one pass there fails nothing, however slowly the switch closed for its check.
    /// </summary>
    [Test]
    public async Task PowerLostJustAfterTheStartsCheck_ForOnePass_FailsNothing()
    {
        var start = await StartUntilTheSwitchHasPassedAsync();

        _rig.Switch.StickOpen();
        await _rig.PassAsync(1);
        await HeadRig.StaysOpenAsync(start, "with the power gone");
        _rig.Switch.Mend();

        Assert.That(await _rig.FinishAsync(start), Is.Null);
        Assert.That(_rig.Journal.WaitForStarts(1).Single().Finding, Is.EqualTo(HeadFinding.StartPassed));
        Assert.That(ReasonOfSupply(), Is.Null);
    }

    /// <summary>
    /// Power that goes for good while the start still waits ends that start as soon as the switch has had its time, and
    /// not only when the start's own is up. Its note names the power, and still says how long the switch took to open.
    /// </summary>
    [Test]
    public async Task PowerLostJustAfterTheStartsCheck_ForGood_EndsTheStartAtOnce()
    {
        var start = await StartUntilTheSwitchHasPassedAsync();

        _rig.Switch.StickOpen();
        await _rig.PassAsync(PassesToClose - 1);
        await HeadRig.StaysOpenAsync(start, "one pass before the switch's time is up");

        // From here the clock stands still, so only this pass can have ended the start.
        await _rig.PassAsync(1);
        Assert.That(await HeadRig.ReasonOfAsync(start), Is.EqualTo(PartReason.HardwareFault));

        var note = _rig.Journal.WaitForStarts(1).Single();
        Assert.That((note.Finding, note.Reason),
            Is.EqualTo((HeadFinding.StartPowerNeverCame, (PartReason?)PartReason.HardwareFault)));
        Assert.That(note.SwitchOpenedAfter,
            Is.InRange(HeadRig.SwitchOpensAfter, HeadRig.SwitchOpensAfter + Limits.LoopPeriod));
        await _rig.AssertHeadAndSupplyAsync(PartReason.HardwareFault, "with the power still gone",
            beside: PartReason.PositionLost);
    }

    /// <summary>A head whose power stays up keeps its hold for as long as it likes.</summary>
    [Test]
    public async Task AHeadThatKeepsItsPower_KeepsItsHold()
    {
        await StartAsync(Doing.Holding);

        await _rig.PassAsync(100);

        _rig.AssertBothHold("a hundred passes later");
        await _rig.AssertHeadAndSupplyAsync(null, "a hundred passes later");
    }

    /// <summary>
    /// One look that throws while the head holds is a fault of the switch's wire, and not power that is gone. Both
    /// motors are let go in that pass, and the fault stays though every look after it is good.
    /// </summary>
    [Test]
    public async Task ASenseThatThrows_NeverCountsAsPower()
    {
        await StartAsync(Doing.Holding);

        _rig.Switch.FailTheNextLook();
        await _rig.PassAsync(1);
        await _rig.AssertHeadAndSupplyAsync(PartReason.HardwareFault, "in that same pass");
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));

        await _rig.PassAsync(10);
        await _rig.AssertHeadAndSupplyAsync(PartReason.HardwareFault, "ten good looks later");
        Assert.That(await _rig.ReasonOfAimAsync(0, 0), Is.EqualTo(PartReason.HardwareFault));
    }

    /// <summary>
    /// A read that hangs lets the switch open. Its time to close runs from the first edge after that, so power that is
    /// back a tenth of a second later is no fault, and power that stays away is one.
    /// </summary>
    [Test]
    public async Task AfterAHangLongerThanTheCut_TheRunningCheckWaitsForTheCloseTime([Values] bool comesBack)
    {
        await FitASwitchThatClosesSlowlyAsync(TimeSpan.FromSeconds(0.1));
        long lastEdgeAt = 0;
        _rig.Switch.RunAfterEachEdge(() => lastEdgeAt = _rig.Clock.GetTimestamp());
        await StartAsync(Doing.Holding);

        _hung = _rig.Pan.HangRead();
        while (_rig.Clock.GetElapsedTime(lastEdgeAt) < TimeSpan.FromSeconds(0.7))
        {
            _rig.Clock.Advance(TimeSpan.FromMilliseconds(10));
            await Task.Delay(1);
            Assert.That(ReasonOfSupply(), Is.Null, "while the read hangs");
        }

        Assert.That(_rig.Switch.IsClosed, Is.False, "after the hang");
        if (!comesBack) _rig.Switch.StickOpen();

        // The pass that was waiting for the read ends with an edge, before the clock moves.
        int edges = _rig.Switch.Edges;
        _hung.LetGo();
        Assert.That(() => _rig.Switch.Edges,
            Is.GreaterThan(edges).After(HeadRig.Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);

        if (!comesBack)
        {
            await AssertTheSwitchHasItsWholeTimeAsync();
            return;
        }

        await AssertNothingTurnsAsync(supply: null);
        await _rig.AssertHeadAndSupplyAsync(null, "once it stood steady with its power");
    }

    /// <summary>
    /// While a motor can't be stopped no edge is made, and the power must go. Power that is still there once the switch
    /// has had its whole time to open is a fault of the switch, beside the motor's own.
    /// </summary>
    [Test]
    public async Task EdgesHeldBackPastTheOpenTime_WithTheSenseStillHigh_IsTheCutNotOpening([Values] bool opens)
    {
        await StartAsync(Doing.Holding);
        if (!opens) _rig.Switch.StickClosed();
        int edges = _rig.Switch.Edges;

        _rig.Pan.FailReads();
        _rig.Pan.FailWrites();
        await _rig.PassAsync(PassesToOpen - 1);
        Assert.That(ReasonOfSupply(), Is.Null, "one pass before the switch's time is up");

        await _rig.PassAsync(2);
        Assert.That(ReasonOfSupply(), Is.EqualTo(opens ? null : PartReason.HardwareFault), "one pass after it");
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.HardwareFault), "for its motor");
        Assert.That(_rig.Switch.Edges, Is.EqualTo(edges), "no edge came meanwhile");
    }

    /// <summary>
    /// The program stands still in the middle of a turn, for so long that the switch opens. The turn is lost and the
    /// head stays where it stands by then, also once its power is back. Power that doesn't come back is a fault, but
    /// only once the switch has had its whole time from the first edge after the standstill.
    /// </summary>
    [Test]
    public async Task AFreezeInTheMiddleOfAMove_TurnsNothingOnceItEnds([Values] bool closesAgain)
    {
        await FitASwitchThatClosesSlowlyAsync(TimeSpan.FromSeconds(0.1));
        Assert.That(await _rig.StartAsync(), Is.Null);
        bool hasStoodStill = false;
        _rig.Switch.RunBeforeEachEdge(() =>
        {
            if (hasStoodStill) return;

            hasStoodStill = true;
            _rig.Clock.Advance(TimeSpan.FromSeconds(0.8));
            TurnThePanByHand();
            if (!closesAgain) _rig.Switch.StickOpen();
        });

        int ended = _rig.Driver.PassesEnded;
        var turn = await _rig.BeginATurnAsync();
        Assert.That(await HeadRig.ReasonOfAsync(turn), Is.EqualTo(PartReason.PositionLost));

        // The pass that stood still, and the one that was due by its end.
        WaitForPasses(ended + 2);
        if (!closesAgain)
        {
            await AssertTheSwitchHasItsWholeTimeAsync();
            return;
        }

        await AssertNothingTurnsAsync(supply: null);
        await _rig.AssertHeadAndSupplyAsync(null, "once it stood steady with its power");
    }

    /// <summary>
    /// With the power gone and the edges still coming, whatever may have let the switch open by itself gives it its
    /// whole time to close again: passes that make no edge, or a program that stood still.
    /// </summary>
    [Test]
    public async Task ABreakInTheEdges_GivesTheSwitchItsWholeTimeAgain([Values] Break between)
    {
        Assert.That(await _rig.StartAsync(), Is.Null);
        _rig.Switch.StickOpen();
        await _rig.PassAsync(PassesToClose - 2);

        var pause = TimeSpan.FromSeconds(0.3);
        switch (between)
        {
            case Break.NoEdges:
                _rig.Pan.FailWrites();
                await _rig.PassAsync(3);
                _rig.Pan.Mend();
                break;
            case Break.PauseBetweenTwoPasses:
                int ended = _rig.Driver.PassesEnded;
                _rig.Clock.Advance(pause);
                WaitForPasses(ended + 1);
                break;
            case Break.PauseInsideAPass:
                _hung = _rig.Pan.HangWrite();
                var pass = _rig.PassAsync(1);
                Assert.That(() => _hung.Reached.IsCompleted,
                    Is.True.After(HeadRig.Patience.Seconds).Seconds.PollEvery(1).MilliSeconds, "the pan's stop");
                _rig.Clock.Advance(pause);
                _hung.LetGo();
                await pass;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(between), between, null);
        }

        await AssertTheSwitchHasItsWholeTimeAsync();
    }

    /// <summary>Starts the head and gives its turn to pan 30 and tilt 10, just begun or landed.</summary>
    private async Task<Task> StartAsync(Doing doing)
    {
        Assert.That(await _rig.StartAsync(), Is.Null);
        var turn = await _rig.BeginATurnAsync();
        if (doing is Doing.Holding) Assert.That(await _rig.FinishTurnAsync(turn), Is.Null);

        return turn;
    }

    /// <summary>
    /// Begins a start on the slowest switch the limits allow, and gives it once that switch has passed its check. The
    /// head isn't steady by then.
    /// </summary>
    private async Task<Task> StartUntilTheSwitchHasPassedAsync()
    {
        await FitASwitchThatClosesSlowlyAsync(Limits.SupplyCloseTime);
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.FirstPassAsync();

        // The switch closes, opens and closes again. Its last edge before it opened came one pass before it had closed,
        // and one pass more must see that it is open.
        int passesToOpen = (int)(HeadRig.SwitchOpensAfter / Limits.LoopPeriod);
        await _rig.PassAsync(PassesToClose + passesToOpen + PassesToClose);

        return start;
    }

    /// <summary>
    /// Takes the power away and holds what the first pass that sees it gone must do. A head that held is then turned
    /// ten degrees by hand, so a pulse left on would turn it back.
    /// </summary>
    private async Task LoseThePowerAsync(Doing doing, Task turn)
    {
        _rig.Switch.StickOpen();
        await _rig.PassAsync(1);

        PartHealth[] lost =
        [
            new(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.PositionLost),
            PartHealth.Ok(DevicePart.ServoSupply)
        ];
        Assert.That(_rig.Driver.State.CheckHealth(), Is.EqualTo(lost), "in the pass that saw it gone");
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)), "in the pass that saw it gone");

        if (doing is Doing.Turning)
            Assert.That(await HeadRig.ReasonOfAsync(turn), Is.EqualTo(PartReason.PositionLost));
        else TurnThePanByHand();
    }

    /// <summary>
    /// Holds that neither motor turns or is sent a pulse for as long as a quiet head takes to be found again, and
    /// longer, and that the supply is held to be this way all along.
    /// </summary>
    private async Task AssertNothingTurnsAsync(PartReason? supply)
    {
        int writes = _rig.Writes.Count();
        var stands = (_rig.Pan.Degrees, _rig.Tilt.Degrees);

        // Two more, for a switch that takes a tenth of a second to close.
        for (int pass = 1; pass <= HeadRig.PassesFromPowerToSteady + 10 + 2; pass++)
        {
            await _rig.PassAsync(1);
            Assert.That((_rig.Pan.Degrees, _rig.Tilt.Degrees), Is.EqualTo(stands), $"in pass {pass}");
            Assert.That(_rig.Writes.Count(), Is.EqualTo(writes), $"in pass {pass}");
            Assert.That(ReasonOfSupply(), Is.EqualTo(supply), $"in pass {pass}");
        }
    }

    /// <summary>
    /// Holds that power that stays away from here on is a fault once the switch has had its whole time to close, and
    /// not before.
    /// </summary>
    private async Task AssertTheSwitchHasItsWholeTimeAsync()
    {
        await _rig.PassAsync(PassesToClose - 1);
        Assert.That(ReasonOfSupply(), Is.Null, "one pass before the switch's time is up");

        await _rig.PassAsync(2);
        Assert.That(ReasonOfSupply(), Is.EqualTo(PartReason.HardwareFault), "one pass after it");
    }

    /// <summary>Puts a head in the rig whose switch gives its power this long after the edge that closes it.</summary>
    private async Task FitASwitchThatClosesSlowlyAsync(TimeSpan closesAfter)
    {
        await _rig.DisposeAsync();
        _rig = new HeadRig(switchClosesAfter: closesAfter);
    }

    /// <summary>Turns the pan to 20 degrees by hand, ten from where it was sent, and lets go.</summary>
    private void TurnThePanByHand()
    {
        _rig.Pan.TurnByHandTo(20);
        _rig.Pan.Mend();
    }

    /// <summary>Waits until the loop has ended this many passes, for a test that moves the clock itself.</summary>
    private void WaitForPasses(int ended) => Assert.That(() => _rig.Driver.PassesEnded,
        Is.GreaterThanOrEqualTo(ended).After(HeadRig.Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);

    /// <summary>What health holds against the motors' supply now, or none.</summary>
    private PartReason? ReasonOfSupply() =>
        _rig.Driver.State.CheckHealth().Single(health => health.Part is DevicePart.ServoSupply).Reason;
}
