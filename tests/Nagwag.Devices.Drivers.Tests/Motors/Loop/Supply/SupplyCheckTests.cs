using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Drivers.Tests.Motors.Hardware;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors.Loop.Supply;

/// <summary>
/// The head's start proves that the switch in the motors' supply closes, opens and closes again, before any reading
/// counts and any motor gets a pulse. A reading made without the motors' power never counts.
/// </summary>
public sealed class SupplyCheckTests
{
    private static readonly HeadLimits Limits = HeadLimits.Provisional;

    private HeadRig _rig = null!;
    private HungCall? _hung;

    /// <summary>A head at rest, with a driver that hasn't started.</summary>
    [SetUp]
    public void FitTheHead() => _rig = new HeadRig();

    /// <summary>Lets go of a read that still hangs, and of the head.</summary>
    [TearDown]
    public async Task LetTheHeadGo()
    {
        _hung?.LetGo();
        _hung = null;
        await _rig.DisposeAsync();
    }

    /// <summary>
    /// With nothing left running the head comes up in 1.1 seconds, both motors told to stop once. One pass earlier it
    /// isn't ready. While the switch is still watched to open, power that is there doesn't make the supply ok yet.
    /// </summary>
    [Test]
    public async Task ACleanStart_Qualifies()
    {
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.FirstPassAsync();

        // The second pass sees the power, and makes no edge, so that the switch must open.
        await _rig.PassAsync(1);
        Assert.That((_rig.Switch.IsPowerOn(), _rig.Switch.Edges), Is.EqualTo((true, 1)), "watched to open");
        var supply = _rig.Driver.State.CheckHealth().Single(health => health.Part is DevicePart.ServoSupply);
        Assert.That(supply.Reason, Is.EqualTo(PartReason.NoResponse), "watched to open");

        await _rig.PassAsync(HeadRig.PassesUntilReadingsCount - 1);
        await _rig.PassAsync(HeadRig.PassesToSettle - 1);
        await HeadRig.StaysOpenAsync(start, "one pass early");

        await _rig.PassAsync(1);
        Assert.That(await HeadRig.ReasonOfAsync(start), Is.Null);
        Assert.That(_rig.Driver.PassesEnded, Is.EqualTo(23), "its first pass and 22 more");
        Assert.That(_rig.Stops, Is.EqualTo((1, 1)));
        await _rig.AssertHeadAndSupplyAsync(null, "once it is up");
    }

    /// <summary>
    /// A switch as slow as the limits allow, to close and to open, still passes, and the head is up in 1.8 s. One pass
    /// earlier it isn't ready.
    /// </summary>
    [Test]
    public async Task TheSlowestSwitchTheLimitsAllow_StillPasses()
    {
        await using var rig = new HeadRig(switchClosesAfter: Limits.SupplyCloseTime,
            switchOpensAfter: Limits.SupplyOpenTime);
        var start = rig.Driver.QualifyAsync(CancellationToken.None);
        await rig.FirstPassAsync();
        await rig.PassAsync(35);
        await HeadRig.StaysOpenAsync(start, "one pass early");

        await rig.PassAsync(1);
        Assert.That(await HeadRig.ReasonOfAsync(start), Is.Null);
        await rig.AssertHeadAndSupplyAsync(null, "once it is up");
    }

    /// <summary>
    /// A switch that is slower by the smallest bit fails its check, and the note says which of the two took too long.
    /// </summary>
    [TestCase(1, 0, HeadFinding.StartPowerNeverCame)]
    [TestCase(0, 1, HeadFinding.StartPowerStayedOn)]
    public async Task ASwitchJustTooSlow_FailsItsCheck(int ticksToClose, int ticksToOpen, HeadFinding finding)
    {
        await using var rig = new HeadRig(
            switchClosesAfter: Limits.SupplyCloseTime + TimeSpan.FromTicks(ticksToClose),
            switchOpensAfter: Limits.SupplyOpenTime + TimeSpan.FromTicks(ticksToOpen));

        Assert.That(await rig.StartAsync(), Is.EqualTo(PartReason.HardwareFault));
        Assert.That(rig.Journal.WaitForStarts(1).Single().Finding, Is.EqualTo(finding));
    }

    /// <summary>
    /// A switch that never opens fails its check, though a look says off once, or twice with a true one between. Only
    /// one that is stuck closed keeps a stuck driver's motors their power, so one wrong look must never hide it.
    /// </summary>
    [TestCase(100)]
    [TestCase(500)]
    [TestCase(950)]
    [TestCase(500, 600)]
    public async Task AStuckSwitch_WithFalseLooksOff_FailsItsCheck(params int[] misreadAfterMilliseconds)
    {
        _rig.Switch.StickClosed();

        Assert.That(await StartWithMisreadLooksAsync(misreadAfterMilliseconds), Is.EqualTo(PartReason.HardwareFault));

        var note = _rig.Journal.WaitForStarts(1).Single();
        Assert.That((note.Finding, note.SwitchOpenedAfter),
            Is.EqualTo((HeadFinding.StartPowerStayedOn, (TimeSpan?)null)));
        await _rig.AssertHeadAndSupplyAsync(PartReason.HardwareFault, "as the start ends");
        Assert.That(_rig.Writes, Is.Empty);
    }

    /// <summary>
    /// One false look off, long before the switch really opens, fails no good switch, and its note has the time the
    /// switch really took.
    /// </summary>
    [Test]
    public async Task OneFalseLookOff_FailsNoGoodSwitch()
    {
        Assert.That(await StartWithMisreadLooksAsync(100), Is.Null);

        var note = _rig.Journal.WaitForStarts(1).Single();
        Assert.That((note.Finding, note.SwitchOpenedAfter),
            Is.EqualTo((HeadFinding.StartPassed, (TimeSpan?)HeadRig.SwitchOpensAfter)));
    }

    /// <summary>
    /// A look that hangs until the switch has opened fails no good switch, though it began sooner than any may open.
    /// The time in the note is then a little long, and never short.
    /// </summary>
    [Test]
    public async Task ASlowLook_RefusesNoGoodSwitch()
    {
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.FirstPassAsync();
        await _rig.PassAsync(5);

        // It begins 0.3 s after the last edge, and comes back 0.65 s after it.
        int ended = _rig.Driver.PassesEnded;
        _hung = _rig.Switch.HangLook();
        _rig.MoveTheClock(Limits.LoopPeriod);
        await _hung.Reached.WaitAsync(HeadRig.Patience);
        _rig.MoveTheClock(TimeSpan.FromMilliseconds(350));
        _hung.LetGo();

        // That pass, and the one that came due meanwhile, before the clock moves on.
        Assert.That(() => _rig.Driver.PassesEnded,
            Is.EqualTo(ended + 2).After(HeadRig.Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);

        var reason = await _rig.FinishAsync(start);
        var note = _rig.Journal.WaitForStarts(1).Single();
        Assert.That((note.Finding, note.SwitchOpenedAfter, reason),
            Is.EqualTo((HeadFinding.StartPassed, (TimeSpan?)TimeSpan.FromMilliseconds(650), (PartReason?)null)));
    }

    /// <summary>
    /// A switch that opens sooner than the shortest hold fails its check, since it might open between two edges, and
    /// the note still has its time. One that holds exactly that long passes.
    /// </summary>
    [TestCase(300, HeadFinding.StartPowerWentTooSoon, PartReason.HardwareFault)]
    [TestCase(350, HeadFinding.StartPassed, null)]
    public async Task ASwitchThatOpensTooSoon_FailsItsCheck(int opensAfterMilliseconds, HeadFinding finding,
        PartReason? reason)
    {
        var opensAfter = TimeSpan.FromMilliseconds(opensAfterMilliseconds);
        await using var rig = new HeadRig(switchOpensAfter: opensAfter);

        Assert.That(await rig.StartAsync(), Is.EqualTo(reason));

        var note = rig.Journal.WaitForStarts(1).Single();
        Assert.That((note.Finding, note.SwitchOpenedAfter), Is.EqualTo((finding, (TimeSpan?)opensAfter)));
        await rig.AssertHeadAndSupplyAsync(reason, "as the start ends");
        Assert.That(rig.Writes, Is.Empty);
    }

    /// <summary>
    /// No motor gets a pulse while the switch is checked, whether it passes or its power stays on after the edges have
    /// stopped. Power that stays on is a fault.
    /// </summary>
    [Test]
    public async Task NoPulseIsWritten_BeforeTheSwitchsCheck([Values] bool staysOn)
    {
        if (staysOn) _rig.Switch.StickClosed();

        Assert.That(await _rig.StartAsync(), Is.EqualTo(staysOn ? PartReason.HardwareFault : null));

        await _rig.AssertHeadAndSupplyAsync(staysOn ? PartReason.HardwareFault : null, "as the start ends");
        Assert.That(_rig.Writes, Is.Empty);
        Assert.That((_rig.Pan.Degrees, _rig.Tilt.Degrees), Is.EqualTo((7.0, -4.0)));
    }

    /// <summary>
    /// A look at the power that throws fails the start for good, though the wire reads well from then on. It was the
    /// look that should have seen the power first.
    /// </summary>
    [Test]
    public async Task ASenseThatThrowsAtTheStart_NeverCountsAsPower([Values] bool throws)
    {
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.FirstPassAsync();
        if (throws) _rig.Switch.FailTheNextLook();

        var reason = await _rig.FinishAsync(start);

        Assert.That(reason, Is.EqualTo(throws ? PartReason.HardwareFault : null));
        await _rig.AssertHeadAndSupplyAsync(reason, "as the start ends");
        Assert.That(_rig.Driver.Aim, Is.EqualTo(throws ? AimAngles.Home : HeadRig.Resting));
        Assert.That(_rig.Writes, Is.Empty);
    }

    /// <summary>
    /// The angles count only once the switch has passed its check and its power has been back a while, since a wire
    /// without power still says an angle. So the aim is home in every pass until the start ends, and then where the
    /// head stands. Wires that have power all the time change nothing.
    /// </summary>
    [Test]
    public async Task AtTheStart_TheAnglesAreReadOnlyAfterTheCutsCheck([Values] bool alwaysHavePower)
    {
        await using var rig = new HeadRig(wiresWakeAfter: TimeSpan.FromSeconds(0.3),
            limits: HeadSamples.Limits(supplySettleTime: TimeSpan.FromSeconds(0.5)));
        if (alwaysHavePower)
        {
            var always = new PretendSupplySwitch(rig.Clock, HeadRig.SwitchOpensAfter);
            always.StickClosed();
            foreach (var motor in new[] { rig.Pan, rig.Tilt }) motor.TakePowerFrom(always);
        }

        var start = rig.Driver.QualifyAsync(CancellationToken.None);
        await rig.FirstPassAsync();
        for (int pass = 1; pass <= HeadRig.PassesToTheBound * 2 && !start.IsCompleted; pass++)
        {
            await rig.PassAsync(1);
            bool isUp = rig.Driver.State.CheckPosition().Reason is null;
            Assert.That(rig.Driver.Aim, Is.EqualTo(isUp ? HeadRig.Resting : AimAngles.Home), $"in pass {pass}");
        }

        Assert.That(await HeadRig.ReasonOfAsync(start), Is.Null);
    }

    /// <summary>
    /// A head that lost its position stays lost while the motors have no power, though both wires then say one steady
    /// angle. Once the power is back it is found again, but only after the wires have settled and the head was steady.
    /// </summary>
    [Test]
    public async Task WhileTheSenseIsLow_NoReadingClearsALostPosition_OrSetsAim()
    {
        var limits = HeadSamples.Limits(supplyCloseTime: TimeSpan.FromSeconds(2));
        await using var rig = new HeadRig(limits: limits);
        Assert.That(await rig.StartAsync(), Is.Null);
        rig.Pan.FailReads();
        await rig.PassAsync(1);
        AssertIsLost("with the power still up");

        rig.Switch.StickOpen();
        rig.Pan.Mend();
        for (int pass = 1; pass <= 10; pass++)
        {
            await rig.PassAsync(1);
            AssertIsLost($"in pass {pass} without power");
        }

        rig.Switch.Mend();
        await rig.PassAsync(1);
        await rig.PassAsync(HeadRig.PassesFromPowerToSteady - 1);
        AssertIsLost("one pass early");

        await rig.PassAsync(1);
        await rig.AssertHeadAndSupplyAsync(null, "once the power has been back a while");
        Assert.That(rig.Driver.Aim, Is.EqualTo(HeadRig.Resting));
        Assert.That(rig.Writes, Is.Empty);
        return;

        void AssertIsLost(string when)
        {
            Assert.That(rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.PositionLost), when);
            Assert.That(rig.Driver.Aim, Is.EqualTo(HeadRig.Resting), when);
            Assert.That(rig.Writes, Is.Empty, when);
        }
    }

    /// <summary>
    /// A pulse that a dead program left on and that can't be stopped keeps the switch open: no edge is ever made, so
    /// the motor never moves. That is the motor's fault, and nobody knows of the supply. One that can be stopped is no
    /// fault.
    /// </summary>
    [Test]
    public async Task AChannelLeftOnThatCantBeDisabled_StartsNoEdge_AndQualifyingFails([Values] bool canBeStopped)
    {
        _rig.Pan.SendPulse(Limits.PanCalibration.PulseAt(35));
        if (!canBeStopped) _rig.Pan.FailWrites();

        var reason = await _rig.StartAsync();
        if (canBeStopped)
        {
            Assert.That(reason, Is.Null);
            Assert.That(_rig.Switch.Edges, Is.Positive);
            return;
        }

        Assert.That(reason, Is.EqualTo(PartReason.HardwareFault));
        AssertOnlyTheMotorIsAtFault("as the start ends");
        await _rig.PassAsync(HeadRig.PassesToTheBound + 10);
        AssertOnlyTheMotorIsAtFault("long after it");
        return;

        void AssertOnlyTheMotorIsAtFault(string when)
        {
            Assert.That(_rig.Driver.State.CheckHealth(),
                Is.EqualTo(new[]
                {
                    new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault),
                    new PartHealth(DevicePart.ServoSupply, PartCondition.Unavailable, PartReason.NoResponse)
                }), when);
            Assert.That(_rig.Switch.Edges, Is.Zero, when);
            Assert.That(_rig.Pan.Degrees, Is.EqualTo(7), when);
        }
    }

    /// <summary>
    /// An angle's read that hangs from the very first pass lets no edge be made, so the switch can't be checked. The
    /// start still ends, once a first temperature would have been too late as well, and says the position is lost. One
    /// that comes back late lets the switch pass, but leaves the head too little time to be steady.
    /// </summary>
    [Test]
    public async Task AnAngleReadThatHangsFromTheStart_StillLetsTheStartEnd([Values] bool comesBack)
    {
        _hung = _rig.Pan.HangRead();
        long startedAt = _rig.Clock.GetTimestamp();
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _hung.Reached.WaitAsync(HeadRig.Patience);
        if (comesBack)
        {
            while (_rig.Clock.GetElapsedTime(startedAt) < TimeSpan.FromSeconds(6)) await LetAMomentPassAsync(50);
            _hung.LetGo();

            // The pass that was waiting for the read ends with an edge, before the clock moves.
            Assert.That(() => _rig.Switch.Edges,
                Is.EqualTo(1).After(HeadRig.Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);
            await _rig.PassAsync(19);
            await HeadRig.StaysOpenAsync(start, "one pass early");
        }

        await AssertItEndsAsLostAsync(start, startedAt);
        var note = _rig.Journal.WaitForStarts(1).Single();
        Assert.That((note.Finding, note.Reason),
            Is.EqualTo((HeadFinding.StartNeverSteady, (PartReason?)PartReason.PositionLost)));
        Assert.That(_rig.Writes, Is.Empty);
        if (!comesBack)
        {
            Assert.That(note.SwitchOpenedAfter, Is.Null);
            Assert.That(_rig.Switch.Edges, Is.Zero);
            return;
        }

        Assert.That(note.SwitchOpenedAfter,
            Is.InRange(HeadRig.SwitchOpensAfter, HeadRig.SwitchOpensAfter + Limits.LoopPeriod));
        await _rig.PassAsync(HeadRig.PassesToSettle);
        await _rig.AssertHeadAndSupplyAsync(null, "once it has stood steady");
        Assert.That(_rig.Writes, Is.Empty);
    }

    /// <summary>
    /// The start's time runs from its very beginning, so first stops that take two seconds don't make it any longer.
    /// </summary>
    [Test]
    public async Task SlowFirstStops_CountInTheStartsTime()
    {
        var slowStop = _rig.Pan.HangWrite();
        _hung = _rig.Pan.HangRead();
        long startedAt = _rig.Clock.GetTimestamp();
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await slowStop.Reached.WaitAsync(HeadRig.Patience);

        _rig.MoveTheClock(TimeSpan.FromSeconds(2));
        slowStop.LetGo();
        await _hung.Reached.WaitAsync(HeadRig.Patience);

        await AssertItEndsAsLostAsync(start, startedAt);
    }

    /// <summary>
    /// A first stop that takes the start's whole time and then fails is still the motor's fault. The position is as
    /// unknown by then, but that says less.
    /// </summary>
    [Test]
    public async Task AStopThatFailsLate_IsStillTheMotorsFault()
    {
        var slowStop = _rig.Pan.HangWrite();
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await slowStop.Reached.WaitAsync(HeadRig.Patience);

        _rig.MoveTheClock(Limits.SampleStaleAge);
        _rig.Pan.FailWrites();
        slowStop.LetGo();

        Assert.That(await HeadRig.ReasonOfAsync(start), Is.EqualTo(PartReason.HardwareFault));
        Assert.That(_rig.Journal.WaitForStarts(1).Single().Finding, Is.EqualTo(HeadFinding.StartStopFailed));
        Assert.That(_rig.Switch.Edges, Is.Zero);
    }

    /// <summary>
    /// A read that hangs while the head holds lets the switch open. Once it has come back every aim is refused until
    /// the power has been back long enough and the head was steady, and no motor gets a pulse before. The next aim
    /// lands.
    /// </summary>
    [Test]
    public async Task AfterAHang_AnAimIsRefused_AndNoPulseIsWritten_UntilThePositionClears()
    {
        long lastEdgeAt = 0;
        _rig.Switch.RunAfterEachEdge(() => lastEdgeAt = _rig.Clock.GetTimestamp());
        await _rig.StartAsync();
        Assert.That(await _rig.TurnAsync(30, 10), Is.Null);
        int writes = _rig.Writes.Count();

        _hung = _rig.Pan.HangRead();
        while (_rig.Clock.GetElapsedTime(lastEdgeAt) < TimeSpan.FromSeconds(0.7)) await LetAMomentPassAsync();
        Assert.That(_rig.Switch.IsClosed, Is.False, "after the hang");
        int edges = _rig.Switch.Edges;
        _hung.LetGo();

        // The pass that was waiting for the read ends with an edge, before the clock moves, and that closes the switch.
        Assert.That(() => _rig.Switch.Edges,
            Is.GreaterThan(edges).After(HeadRig.Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);

        // A tick may be due by then, so the power is first seen at this very moment or one pass later.
        for (int pass = 1; pass < HeadRig.PassesFromPowerToSteady; pass++) await PassWithAnAimAsync();
        await _rig.PassAsync(2);
        Assert.That(await _rig.TurnAsync(0, 0), Is.Null, "the aim after that");
        return;

        async Task PassWithAnAimAsync()
        {
            await _rig.PassAsync(1);
            var aim = _rig.AimAsync(0, 0);
            Assert.That(aim.IsCompleted, Is.True, "an aim was taken too early");
            Assert.That(await HeadRig.ReasonOfAsync(aim), Is.EqualTo(PartReason.PositionLost));
            Assert.That(_rig.Writes.Count(), Is.EqualTo(writes));
        }
    }

    /// <summary>
    /// Starts the head with each look at the power misread that comes this long after the check's last edge, and gives
    /// why the start failed, or none when it came up.
    /// </summary>
    private async Task<PartReason?> StartWithMisreadLooksAsync(params int[] afterMilliseconds)
    {
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.FirstPassAsync();

        // The switch closes at the first pass's edge, so that one is also the last, and each pass looks once.
        int passes = 0;
        foreach (int after in afterMilliseconds)
        {
            int look = (int)(TimeSpan.FromMilliseconds(after) / Limits.LoopPeriod);
            await _rig.PassAsync(look - 1 - passes);
            _rig.Switch.MisreadTheNextLook();
            await _rig.PassAsync(1);
            passes = look;
        }

        return await _rig.FinishAsync(start);
    }

    /// <summary>
    /// Holds that a start that began then ends as a lost position when a first temperature would be too late, and at
    /// most half a second after that. It moves the clock there itself.
    /// </summary>
    private async Task AssertItEndsAsLostAsync(Task start, long startedAt)
    {
        var latest = Limits.SampleStaleAge + TimeSpan.FromSeconds(0.5);
        while (!start.IsCompleted && _rig.Clock.GetElapsedTime(startedAt) < latest)
        {
            _rig.MoveTheClock(Limits.LoopPeriod);

            // Whatever is due has this long to end the start before the clock moves on.
            await Task.WhenAny(start, Task.Delay(5));
        }

        // The clock stands still from here, so a start that ends now has still ended by the latest moment.
        await Task.WhenAny(start, Task.Delay(HeadRig.Patience));
        Assert.That(start.IsCompleted, Is.True, "still under way at the latest moment");
        Assert.That(_rig.Clock.GetElapsedTime(startedAt), Is.GreaterThanOrEqualTo(Limits.SampleStaleAge), "too early");
        Assert.That(await HeadRig.ReasonOfAsync(start), Is.EqualTo(PartReason.PositionLost));
    }

    /// <summary>
    /// Moves the clock on by this little, and gives the loop a moment for whatever is due. It waits for no pass, since
    /// a read that hangs makes one take longer.
    /// </summary>
    private async Task LetAMomentPassAsync(int milliseconds = 10)
    {
        _rig.MoveTheClock(TimeSpan.FromMilliseconds(milliseconds));
        await Task.Delay(1);
    }
}
