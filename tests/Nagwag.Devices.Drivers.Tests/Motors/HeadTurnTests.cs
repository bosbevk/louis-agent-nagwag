using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Drivers.Tests.Motors.Hardware;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors;

/// <summary>
/// The head turns one aim at a time, begins each turn from where it was seen to stand still, and ends every one:
/// landed, let go or failed.
/// </summary>
public sealed class HeadTurnTests
{
    private static readonly HeadLimits Limits = HeadLimits.Provisional;

    private HeadRig _rig = null!;
    private HungCall? _hung;

    /// <summary>A head at rest, with a driver that hasn't started.</summary>
    [SetUp]
    public void FitTheHead()
    {
        _rig = new HeadRig();
        _hung = null;
    }

    /// <summary>Lets go of a call that still hangs, and of the head.</summary>
    [TearDown]
    public async Task LetTheHeadGo()
    {
        _hung?.LetGo();
        await _rig.DisposeAsync();
    }

    /// <summary>
    /// An aim asked for in the middle of another's turn waits: nothing is sent for it until the first has landed, and
    /// then it lands too.
    /// </summary>
    [Test]
    public async Task ASecondMove_WritesNothing_UntilTheFirstHasReturned()
    {
        await _rig.StartAsync();
        var first = _rig.AimAsync(30, 10);
        await _rig.PassAsync(1);
        _rig.WaitForWrites((2, 2));

        var second = _rig.AimAsync(-30, -10);
        Assert.That(await _rig.FinishTurnAsync(first), Is.Null, "the first");
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo((2, 2)), "as the first landed");
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(30, 10)));

        Assert.That(await _rig.FinishTurnAsync(second), Is.Null, "the second");
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(-30, -10)));
        Assert.That(MicrosecondsTo(AimAxis.Pan), Is.EqualTo(new[] { 1578, 1833, 1167 }));
    }

    /// <summary>
    /// A caller that gives up while it waits for its turn is let go at once, with no pass going by. Nothing was sent
    /// for it, and the turn under way still lands.
    /// </summary>
    [Test]
    public async Task ASecondMove_GivenUpOnWhileItWaits_EndsAtOnce()
    {
        await _rig.StartAsync();
        using var givingUp = new CancellationTokenSource();
        var first = _rig.AimAsync(30, 10);
        await _rig.PassAsync(1);
        var second = _rig.AimAsync(-30, -10, givingUp.Token);

        await givingUp.CancelAsync();
        Assert.That(() => second.WaitAsync(HeadRig.Patience), Throws.InstanceOf<OperationCanceledException>());

        Assert.That(await _rig.FinishTurnAsync(first), Is.Null);
        await _rig.PassAsync(3);
        Assert.That(MicrosecondsTo(AimAxis.Pan), Is.EqualTo(new[] { 1578, 1833 }));
    }

    /// <summary>
    /// A call's own clock starts when its turn comes. So an aim that waits behind a slow turn, and is slow itself,
    /// still lands, later than one call may take.
    /// </summary>
    [Test]
    public async Task ASecondMove_BehindASlowOne_HasItsOwnTimeToLand()
    {
        await _rig.StartAsync();
        var first = _rig.AimAsync(30, 10);
        await _rig.PassUntilSentAsync((2, 2));
        long askedAt = _rig.Clock.GetTimestamp();
        var second = _rig.AimAsync(-30, -10);

        await WanderInMidTurnAsync();
        Assert.That(await _rig.FinishTurnAsync(first), Is.Null, "the first");
        await _rig.WaitForATurnAsync();
        await _rig.PassUntilSentAsync((3, 3));
        await WanderInMidTurnAsync();
        Assert.That(await _rig.FinishTurnAsync(second), Is.Null, "the second");

        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(-30, -10)));
        Assert.That(_rig.Clock.GetElapsedTime(askedAt), Is.GreaterThan(TimeSpan.FromSeconds(4.5)));
    }

    /// <summary>
    /// Readings of where the head stood before its pulse say nothing of the turn, even when it stood there for long and
    /// close to the aim. So motors that start late still land, on one pulse for the target.
    /// </summary>
    [TestCase(0)]
    [TestCase(2)]
    public async Task ReadingsFromBeforeAPulse_NeverSettleItsMove(int passesLate)
    {
        await _rig.StartAsync();
        await _rig.PassAsync(20);
        foreach (var servo in new[] { _rig.Pan, _rig.Tilt }) servo.StartLateBy(Limits.LoopPeriod * passesLate);

        Assert.That(await _rig.TurnAsync(12, -8), Is.Null);

        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(12, -8)));
        Assert.That(MicrosecondsTo(AimAxis.Pan), Is.EqualTo(new[] { 1578, 1633 }));
        Assert.That(MicrosecondsTo(AimAxis.Tilt), Is.EqualTo(new[] { 1456, 1411 }));
    }

    /// <summary>
    /// A pulse that can't be sent in the middle of a turn ends it as a fault: both motors are stopped, no pulse
    /// follows, and every aim after it fails the same way, one past the reach too. Only a new driver comes up, stopping
    /// both first.
    /// </summary>
    [TestCase(AimAxis.Pan, 3, 2)]
    [TestCase(AimAxis.Tilt, 3, 3)]
    public async Task AFailedPulseWrite_IsHeld(AimAxis failing, int panWrites, int tiltWrites)
    {
        await _rig.StartAsync();
        Assert.That(await _rig.TurnAsync(20, 10), Is.Null);
        var (pan, tilt) = _rig.Stops;

        _rig.MotorOf(failing).FailPulses();
        Assert.That(await _rig.TurnAsync(-20, -10), Is.EqualTo(PartReason.HardwareFault));

        Assert.That(_rig.Pan.Stops, Is.GreaterThan(pan));
        Assert.That(_rig.Tilt.Stops, Is.GreaterThan(tilt));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
        await TheFaultStaysHeldAsync((panWrites, tiltWrites));

        await _rig.Driver.StopAsync(CancellationToken.None);
        _rig.MotorOf(failing).Mend();
        (pan, tilt) = _rig.Stops;
        await using var next = _rig.DriverOn(_rig.Clock);
        Assert.That(await _rig.FinishAsync(next.QualifyAsync(CancellationToken.None)), Is.Null, "a new driver");
        Assert.That(_rig.Stops, Is.EqualTo((pan + 1, tilt + 1)));
    }

    /// <summary>
    /// A motor that can't be stopped after its pulse failed is asked again in every pass. That is still a fault and not
    /// a lost position, though the switch opens without its edges and the position is lost beside it. It stays one once
    /// the stop works and the motor is off.
    /// </summary>
    [Test]
    public async Task AFailedPulseWrite_WhoseStopFailsToo_IsStoppedAgainInEveryPass()
    {
        await _rig.StartAsync();
        Assert.That(await _rig.TurnAsync(20, 10), Is.Null);

        _rig.Pan.FailWrites();
        Assert.That(await _rig.TurnAsync(-20, -10), Is.EqualTo(PartReason.HardwareFault));
        int stops = _rig.Pan.Stops;
        await _rig.PassAsync(HeadRig.PassesToTheBound + 5);

        Assert.That(_rig.Pan.Stops, Is.GreaterThanOrEqualTo(stops + HeadRig.PassesToTheBound));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Unknown, PulseState.Off)));
        Assert.That((_rig.Switch.IsClosed, _rig.Driver.State.IsPositionLost), Is.EqualTo((false, true)));
        await TheFaultStaysHeldAsync((3, 2));

        _rig.Pan.Mend();
        await _rig.PassAsync(HeadRig.PassesToSettle + 2);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)), "once the stop works");
        await TheFaultStaysHeldAsync((3, 2));
    }

    /// <summary>
    /// A pulse that never comes back holds the loop, never the caller: the call ends on its own clock, not a pass
    /// before, with the position lost. Once the pulse does come back, both motors are stopped and no pulse follows it.
    /// That holds too where a loop may stand still for longer than the call waits.
    /// </summary>
    [TestCase(1)]
    [TestCase(10)]
    public async Task AMoveWhosePulseWriteHangs_EndsAsPositionLost(int secondsTheLoopMayStandStill)
    {
        var openTime = TimeSpan.FromSeconds(secondsTheLoopMayStandStill);
        await using var rig = new HeadRig(limits: HeadSamples.Limits(supplyOpenTime: openTime));
        await rig.StartAsync();
        _hung = rig.Pan.HangWrite();
        var turn = rig.AimAsync(30, 10);

        rig.Clock.Advance(Limits.LoopPeriod);
        await Task.WhenAny(_hung.Reached, Task.Delay(HeadRig.Patience));
        Assert.That(_hung.Reached.IsCompleted, Is.True, "The pulse that hangs was never sent.");
        rig.Clock.Advance(TimeSpan.FromSeconds(4.5) - Limits.LoopPeriod * 2);
        await HeadRig.StaysOpenAsync(turn, "a pass early");

        rig.Clock.Advance(Limits.LoopPeriod);
        Assert.That(await HeadRig.ReasonOfAsync(turn), Is.EqualTo(PartReason.PositionLost));
        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.PositionLost), "the health");
        Assert.That(await rig.ReasonOfAimAsync(10, 0), Is.EqualTo(PartReason.PositionLost), "the next aim");

        // Both were told to stop once at the start. The tilt is told last.
        _hung.LetGo();
        Assert.That(() => rig.Tilt.Stops, Is.GreaterThan(1).After(10_000, 1));
        Assert.That(rig.Pan.Pulse, Is.Null);
        Assert.That((rig.Pan.Writes.Count, rig.Tilt.Writes.Count), Is.EqualTo((1, 0)));
    }

    /// <summary>
    /// A head stopped in the middle of a turn lets an aim that waits go at once, and the turn itself only once both
    /// motors are off. Both end as cancellations, and nothing was sent for the one that waited.
    /// </summary>
    [Test]
    public async Task AMoveUnderWay_EndsWhenTheDriverStops_AfterItsPulses()
    {
        await _rig.StartAsync();
        var underWay = _rig.AimAsync(30, 10);
        await _rig.PassAsync(1);
        _rig.WaitForWrites((2, 2));
        var waiting = _rig.AimAsync(-30, -10);

        _hung = _rig.Pan.HangWrite();
        var stop = _rig.Driver.StopAsync(CancellationToken.None);
        await Task.WhenAny(_hung.Reached, Task.Delay(HeadRig.Patience));
        Assert.That(() => waiting.WaitAsync(HeadRig.Patience), Throws.InstanceOf<OperationCanceledException>());
        await HeadRig.StaysOpenAsync(underWay, "with a motor not yet stopped");

        _hung.LetGo();
        Assert.That(() => underWay.WaitAsync(HeadRig.Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
        await stop.WaitAsync(HeadRig.Patience);
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo((2, 2)));
    }

    /// <summary>
    /// A motor that fits a little badly, by less than half a degree, faces the aim it was asked for, and its pulse
    /// isn't touched again.
    /// </summary>
    [Test]
    public async Task AFitOffByLessThanHalfADegree_FacesTheAimExactly_WithNoTrim()
    {
        await _rig.StartAsync();
        _rig.Pan.LandOffBy(0.3);

        Assert.That(await _rig.TurnAsync(30, 10), Is.Null);
        await _rig.PassAsync(10);

        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(30, 10)));
        Assert.That(MicrosecondsTo(AimAxis.Pan), Is.EqualTo(new[] { 1578, 1833 }));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Driving, PulseState.Driving)), "both keep their pulses");
    }

    /// <summary>
    /// A motor that still stands just beside its aim after two trims is let go, so taking its jam away moves nothing,
    /// while the one that landed keeps its pulse. The turn fails once the head stands still again, the head stays well,
    /// and the next turn starts that motor where it stands.
    /// </summary>
    [Test]
    public async Task AMissedLanding_LetsGoOfTheMotorThatMissed()
    {
        await _rig.StartAsync();
        _rig.Pan.JamAt(28.4);
        var turn = _rig.AimAsync(30, 10);

        for (int pass = 0; pass < HeadRig.PassesToTheMoveBound && _rig.Pan.Stops == 1; pass++) await _rig.PassAsync(1);
        await HeadRig.StaysOpenAsync(turn, "just let go");

        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.BadReadings));
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(28, 10)));
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)));
        Assert.That(_rig.Pan.Pulse, Is.Null);
        Assert.That(MicrosecondsTo(AimAxis.Tilt), Is.EqualTo(new[] { 1456, 1611 }));

        _rig.Pan.Mend();
        await _rig.PassAsync(10);
        Assert.That(_rig.Pan.Degrees, Is.EqualTo(28.4).Within(0.001), "with the jam taken away");
        Assert.That(_rig.Tilt.Degrees, Is.EqualTo(10).Within(0.001));

        Assert.That(await _rig.TurnAsync(-30, 0), Is.Null, "the next aim");
        Assert.That(MicrosecondsTo(AimAxis.Pan), Is.EqualTo(new[] { 1578, 1833, 1851, 1869, 1816, 1167 }));
    }

    /// <summary>
    /// A head that rests past its reach is a head that is known. An aim out there is refused, and one inside brings it
    /// in, each motor starting from where it really stands.
    /// </summary>
    [Test]
    public async Task AHeadRestingPastItsReach_IsBroughtInByAnAimInsideIt()
    {
        await using var rig = new HeadRig(new AimAngles(62, -50));

        Assert.That(await rig.StartAsync(), Is.Null);
        Assert.That(rig.Driver.Aim, Is.EqualTo(new AimAngles(62, -50)));
        Assert.That(() => rig.AimAsync(62, 0), Throws.InstanceOf<ArgumentOutOfRangeException>());
        Assert.That(rig.Writes, Is.Empty);

        Assert.That(await rig.TurnAsync(0, 0), Is.Null);
        Assert.That(rig.Driver.Aim, Is.EqualTo(AimAngles.Home));
        Assert.That(HeadRig.Microseconds(rig.Pan), Is.EqualTo(new[] { 2189, 1500 }));
        Assert.That(HeadRig.Microseconds(rig.Tilt), Is.EqualTo(new[] { 944, 1500 }));
    }

    /// <summary>
    /// Each motor gets the pulses of its own axis, here a pan that turns through gears, whose pulse falls as its angle
    /// rises, beside a bare tilt. The pulses are written out, since the pretend motors would follow a wrong one.
    /// </summary>
    [Test]
    public async Task ATurn_UsesEachAxissOwnCalibration()
    {
        await using var geared = new HeadRig(limits: HeadSamples.Limits(HeadSamples.GearedAxis()));
        await geared.StartAsync();
        await _rig.StartAsync();

        Assert.That(await geared.TurnAsync(35, 35), Is.Null);
        Assert.That(geared.Driver.Aim, Is.EqualTo(new AimAngles(35, 35)));
        Assert.That(HeadRig.Microseconds(geared.Pan), Is.EqualTo(new[] { 1344, 722 }));
        Assert.That(HeadRig.Microseconds(geared.Tilt), Is.EqualTo(new[] { 1456, 1889 }));

        Assert.That(await _rig.TurnAsync(35, 35), Is.Null, "both bare");
        Assert.That(MicrosecondsTo(AimAxis.Pan), Is.EqualTo(new[] { 1578, 1889 }));
        Assert.That(MicrosecondsTo(AimAxis.Tilt), Is.EqualTo(new[] { 1456, 1889 }));
    }

    /// <summary>
    /// One wrong reading in the pass that takes an aim, or in the pass before it, never becomes a motor's first pulse.
    /// The turn begins once the head reads steady again, from where it really stands, and lands.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task OneWrongReading_NeverSetsAPulse_AsATurnBegins(bool inThePassThatTakesTheAim)
    {
        await using var rig = new HeadRig(new AimAngles(35, 0));
        await rig.StartAsync();

        rig.Pan.MisreadOnceAs(41);
        if (!inThePassThatTakesTheAim) await rig.PassAsync(1);
        var turn = rig.AimAsync(0, 0);
        await rig.PassAsync(HeadRig.PassesToSettle);
        Assert.That(rig.Writes, Is.Empty, "before the head is steady again");

        Assert.That(await rig.FinishTurnAsync(turn), Is.Null);
        Assert.That(rig.Driver.Aim, Is.EqualTo(AimAngles.Home));
        Assert.That(HeadRig.Microseconds(rig.Pan), Is.EqualTo(new[] { 1889, 1500 }));
    }

    /// <summary>
    /// A head at rest that starts to wander is lost one second after it was last steady. An aim asked for in that
    /// second waits for it, sends nothing and ends with it, and never buys the head more time.
    /// </summary>
    [Test]
    public async Task AMoveThatNeverBegins_EndsWithTheHeadLost_OnTheHeadsOwnClock()
    {
        await _rig.StartAsync();

        // Its first reading is still a true one, so the head was last steady in the first of these passes.
        _rig.Pan.Wander(2);
        await _rig.PassAsync(11);
        var turn = _rig.AimAsync(0, 0);
        await _rig.PassAsync(HeadRig.PassesToTheBound - 11);
        await HeadRig.StaysOpenAsync(turn, "a pass early");
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null, "a pass early");

        await _rig.PassAsync(1);
        Assert.That(await HeadRig.ReasonOfAsync(turn), Is.EqualTo(PartReason.PositionLost));
        Assert.That(_rig.Writes, Is.Empty);
    }

    /// <summary>
    /// A head marked as stopped, or locked out, after an aim was let in and before its turn begins, isn't turned:
    /// nothing is sent, and the call says what was found. The note tells the two apart.
    /// </summary>
    [TestCase(HeadFinding.TurnStopped)]
    [TestCase(HeadFinding.TurnLockedOut)]
    public async Task AFaultFoundAsATurnBegins_SendsNothing(HeadFinding found)
    {
        await _rig.StartAsync();
        var turn = _rig.AimAsync(30, 10);
        if (found is HeadFinding.TurnStopped) _rig.Driver.State.MarkStopped();
        else _rig.Driver.State.LockOut();

        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.ProtectionLockout));
        Assert.That(_rig.Writes, Is.Empty);
        Assert.That(_rig.Journal.WaitForTurns(1).Single().Finding, Is.EqualTo(found));
    }

    /// <summary>
    /// The held fault is said for as long as the head runs, by its health and to every aim, one past the reach too. No
    /// pulse is sent beyond these, and the aim stays where the head last stood.
    /// </summary>
    private async Task TheFaultStaysHeldAsync((int Pan, int Tilt) writes)
    {
        await _rig.PassAsync(10);

        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.HardwareFault));
        Assert.That(await _rig.ReasonOfAimAsync(35, 35), Is.EqualTo(PartReason.HardwareFault), "a corner");
        Assert.That(await _rig.ReasonOfAimAsync(36, 0), Is.EqualTo(PartReason.HardwareFault), "past the reach");
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(20, 10)));
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo(writes));
    }

    /// <summary>Keeps a head that turns from standing steady for 2.5 seconds.</summary>
    private async Task WanderInMidTurnAsync()
    {
        _rig.Pan.Wander(2);
        await _rig.PassAsync(50);
        _rig.Pan.Mend();
    }

    /// <summary>Every pulse this axis's motor was sent, to the nearest microsecond.</summary>
    private int[] MicrosecondsTo(AimAxis axis) => HeadRig.Microseconds(_rig.MotorOf(axis));
}
