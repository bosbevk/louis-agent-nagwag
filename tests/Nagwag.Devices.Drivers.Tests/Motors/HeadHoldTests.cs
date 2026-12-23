using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Tests.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Motors;

/// <summary>
/// A turn that is given up on, or out of time, holds the head where it was last read, and only at a reading that can be
/// true and lies in its reach. Any other lets both motors go.
/// </summary>
public sealed class HeadHoldTests
{
    private static readonly HeadLimits Limits = HeadLimits.Provisional;

    private CancellationTokenSource _givingUp = null!;
    private HeadRig _rig = null!;

    /// <summary>A head at rest, facing home, and a caller who may give up.</summary>
    [SetUp]
    public void FitTheHead()
    {
        _givingUp = new CancellationTokenSource();
        _rig = new HeadRig(AimAngles.Home);
    }

    /// <summary>Lets go of the head and its caller.</summary>
    [TearDown]
    public async Task LetTheHeadGo()
    {
        await _rig.DisposeAsync();
        _givingUp.Dispose();
    }

    /// <summary>
    /// A turn given up on half way holds both motors where they were just read, with one pulse each. The caller hears
    /// of it once the head stands still, and not a pass before.
    /// </summary>
    [Test]
    public async Task CancelledMove_HoldsThePulseAtTheAngleLastRead_AndReturnsOnceTheAngleSettles()
    {
        await _rig.StartAsync();
        var turn = await BeginATurnAsync(30, 10);

        await GiveUpInTheNextPassAsync();
        _rig.WaitForWrites((3, 3));
        await _rig.PassAsync(HeadRig.PassesToSettle);
        await HeadRig.StaysOpenAsync(turn, "a pass early");
        await _rig.PassAsync(1);

        AssertGivenUp(turn);
        await _rig.PassAsync(10);
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833, 1756 }));
        Assert.That(HeadRig.Microseconds(_rig.Tilt), Is.EqualTo(new[] { 1500, 1611, 1611 }));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Driving, PulseState.Driving)));
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(23, 10)));

        Assert.That(await _rig.TurnAsync(30, 10), Is.Null, "the next aim");
    }

    /// <summary>
    /// Readings from before a hold say nothing of it, even of a head that stood still for long enough. Here a motor
    /// that starts late and fits badly moves on to a little past its hold, and the call stays open until it stands
    /// still there.
    /// </summary>
    [Test]
    public async Task ReadingsFromBeforeAHold_NeverSettleIt()
    {
        await _rig.StartAsync();
        _rig.Pan.StartLateBy(Limits.LoopPeriod * 2);
        _rig.Pan.LandOffBy(3);
        var turn = await BeginATurnAsync(20, 0);

        // It comes to rest at 23 in the third pass, and has just stood there for the whole steady time.
        await _rig.PassAsync(2 + HeadRig.PassesToSettle);
        await GiveUpInTheNextPassAsync();
        _rig.WaitForWrites((3, 3));

        // It moves on to 26 in the third pass from here.
        await _rig.PassAsync(2 + HeadRig.PassesToSettle);
        await HeadRig.StaysOpenAsync(turn, "a pass early");
        await _rig.PassAsync(1);

        AssertGivenUp(turn);
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1722, 1756 }));
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(26, 0)));
    }

    /// <summary>
    /// One wrong reading in the pass that finds a turn given up on never becomes a hold: not one off the motor's way,
    /// and not one past its own axis's reach, the tilt's 20 degrees here. No pulse is sent to either motor, both are
    /// let go, and the head is lost until it is steady.
    /// </summary>
    [TestCase(AimAxis.Pan, 60, 30, 0, 0)]
    [TestCase(AimAxis.Pan, -20, 30, 0, 0)]
    [TestCase(AimAxis.Tilt, 22, 30, 18, 0)]
    [TestCase(AimAxis.Pan, 40, 35, 0, 1)]
    public async Task OneWrongReading_NeverSetsAPulse_AsAHold(
        AimAxis wrong, double reading, int panDegrees, int tiltDegrees, int passesOnTheWay)
    {
        var reach = new AimReach(new AngleRange(-35, 35), new AngleRange(-20, 20));
        await using var rig = new HeadRig(AimAngles.Home, HeadSamples.Limits(reach: reach));
        await rig.StartAsync();
        var turn = rig.AimAsync(panDegrees, tiltDegrees, _givingUp.Token);
        await rig.PassAsync(1);
        rig.WaitForWrites((2, 2));
        await rig.PassAsync(passesOnTheWay);

        rig.MotorOf(wrong).MisreadOnceAs(reading);
        await _givingUp.CancelAsync();
        await rig.PassAsync(1);

        await AssertLetGoAsync(rig, turn);
        Assert.That(await rig.TurnAsync(panDegrees, tiltDegrees), Is.Null, "the next aim");
    }

    /// <summary>
    /// When the reading before was the wrong one, the head is still held at the true one, here on motors that haven't
    /// begun to turn.
    /// </summary>
    [Test]
    public async Task OneWrongReading_BeforeATrueOne_IsNeverHeldAt()
    {
        await _rig.StartAsync();
        _rig.Pan.StartLateBy(Limits.LoopPeriod * 2);
        var turn = await BeginATurnAsync(30, 0);
        _rig.Pan.MisreadOnceAs(5);
        await _rig.PassAsync(1);

        await GiveUpInTheNextPassAsync();
        _rig.WaitForWrites((3, 3));
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833, 1500 }));

        await _rig.PassAsync(HeadRig.PassesToSettle + 1);
        AssertGivenUp(turn);
        Assert.That(_rig.Driver.Aim, Is.EqualTo(AimAngles.Home));
    }

    /// <summary>
    /// A motor that stands more than a degree past its reach isn't held there, though it is no wrong reading: a few
    /// such holds in a row could walk the head out to its post.
    /// </summary>
    [Test]
    public async Task AMotorThatLandsPastItsReach_IsLetGo_NotHeld()
    {
        await _rig.StartAsync();
        _rig.Pan.LandOffBy(3);
        var turn = await BeginATurnAsync(35, 0);
        await _rig.PassAsync(2);
        Assert.That(_rig.Pan.Degrees, Is.EqualTo(38).Within(0.001));

        await GiveUpInTheNextPassAsync();

        await AssertLetGoAsync(_rig, turn);
        _rig.Pan.Mend();
        Assert.That(await _rig.TurnAsync(0, 0), Is.Null, "the next aim");
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1889, 1922, 1500 }));
    }

    /// <summary>
    /// A held head that never stands still is lost one second after it was held. Its caller hears it then and not
    /// sooner, both motors are let go, and the next aim is refused.
    /// </summary>
    [Test]
    public async Task CancelledMove_ThatNeverSettles_LosesThePosition_AndStopsBothPulses()
    {
        await _rig.StartAsync();
        var turn = await BeginATurnAsync(30, 10);
        await GiveUpInTheNextPassAsync();
        _rig.WaitForWrites((3, 3));

        _rig.Pan.Wander(2);
        await _rig.PassAsync(HeadRig.PassesToTheBound - 1);
        await HeadRig.StaysOpenAsync(turn, "a pass early");
        await _rig.PassAsync(1);

        Assert.That(await HeadRig.ReasonOfAsync(turn), Is.EqualTo(PartReason.PositionLost));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
        Assert.That(await _rig.ReasonOfAimAsync(10, 0), Is.EqualTo(PartReason.PositionLost), "the next aim");
    }

    /// <summary>
    /// A turn given up on before it began holds nothing new: the head keeps the pulses it had, and the caller hears of
    /// it once the head is steady again.
    /// </summary>
    [Test]
    public async Task CancelledMove_BeforeItBegins_SendsNothing()
    {
        await _rig.StartAsync();
        Assert.That(await _rig.TurnAsync(20, 10), Is.Null);
        _rig.Pan.MisreadOnceAs(26);
        var turn = _rig.AimAsync(0, 0, _givingUp.Token);
        await _rig.PassAsync(1);

        await GiveUpInTheNextPassAsync();
        await _rig.PassAsync(HeadRig.PassesToSettle - 1);
        await HeadRig.StaysOpenAsync(turn, "a pass early");
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo((2, 2)));
        await _rig.PassAsync(1);

        AssertGivenUp(turn);
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo((2, 2)), "at the end");
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Driving, PulseState.Driving)));
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(20, 10)));
    }

    /// <summary>
    /// A caller who gives up in the very pass that finds a motor beside its aim gets the hold it asked for, and not a
    /// missed landing.
    /// </summary>
    [Test]
    public async Task CancelledMove_AsItsLandingIsMissed_IsHeldAllTheSame()
    {
        await _rig.StartAsync();
        _rig.Pan.JamAt(28.4);
        var turn = await BeginATurnAsync(30, 10);

        // It stands at the jam from the second of these passes on, and is steady in the one after them.
        await _rig.PassAsync(1 + HeadRig.PassesToSettle);
        await GiveUpInTheNextPassAsync();
        _rig.WaitForWrites((3, 3));
        await _rig.PassAsync(HeadRig.PassesToSettle + 1);

        AssertGivenUp(turn);
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833, 1816 }));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Driving, PulseState.Driving)));
    }

    /// <summary>
    /// A hold that can't be sent is a fault, and the caller who gave up hears that and not a cancellation. Both motors
    /// are let go.
    /// </summary>
    [Test]
    public async Task AHoldThatCantBeSent_IsAHeldFault()
    {
        await _rig.StartAsync();
        var turn = await BeginATurnAsync(30, 10);

        _rig.Tilt.FailPulses();
        await _givingUp.CancelAsync();

        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.HardwareFault));
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.HardwareFault));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
    }

    /// <summary>
    /// A head that never stands still gets its whole time to land, counted from the pass that took the aim though one
    /// wrong reading made the turn begin late, and is then held. A caller who gives up only now changes nothing, and
    /// the call fails once the head stands still. The head stays well.
    /// </summary>
    [Test]
    public async Task AMovePastItsBound_HoldsBoth_AndFailsAsNoResponse()
    {
        await _rig.StartAsync();
        _rig.Pan.MisreadOnceAs(12);
        var turn = _rig.AimAsync(30, 10, _givingUp.Token);

        // The pass that takes the aim misreads, and the head is steady again in the last of these.
        int passesGone = 1 + HeadRig.PassesToSettle + 1;
        await _rig.PassAsync(passesGone);
        _rig.WaitForWrites((2, 2));

        // Every second reading is off from the next pass but one, the one in the pass that ends its time too.
        await _rig.PassAsync(1);
        _rig.Pan.Wander(2);
        await _rig.PassAsync(HeadRig.PassesToTheMoveBound - passesGone - 1);
        await HeadRig.StaysOpenAsync(turn, "a pass early");
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null, "a pass early");
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo((2, 2)), "a pass early");

        await _rig.PassAsync(1);
        _rig.WaitForWrites((3, 3));
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833, 1856 }));
        Assert.That(HeadRig.Microseconds(_rig.Tilt), Is.EqualTo(new[] { 1500, 1611, 1611 }));

        await _givingUp.CancelAsync();
        await _rig.PassAsync(3);
        await HeadRig.StaysOpenAsync(turn, "while it still wanders");
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo((3, 3)), "after giving up");

        _rig.Pan.Mend();
        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.NoResponse));
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo((3, 3)), "at the end");
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(32, 10)));
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null);
        Assert.That(await _rig.TurnAsync(30, 10), Is.Null, "the next aim");
    }

    /// <summary>
    /// A motor that stands still far from its pulse has neither landed nor missed, so its turn goes on until its time
    /// is up, and it is held where it stands.
    /// </summary>
    [Test]
    public async Task AMovePastItsBound_OfAMotorThatIsStuck_HoldsItWhereItStands()
    {
        await using var rig = new HeadRig();
        await rig.StartAsync();
        rig.Pan.JamAt(15);
        var turn = rig.AimAsync(30, 10);

        await rig.PassAsync(HeadRig.PassesToTheMoveBound);
        await HeadRig.StaysOpenAsync(turn, "a pass early");
        Assert.That(HeadRig.Microseconds(rig.Pan), Is.EqualTo(new[] { 1578, 1833 }), "a pass early");
        await rig.PassAsync(1);
        rig.WaitForWrites((3, 3));

        Assert.That(await rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.NoResponse));
        Assert.That(HeadRig.Microseconds(rig.Pan), Is.EqualTo(new[] { 1578, 1833, 1667 }));
        Assert.That(rig.Driver.Aim, Is.EqualTo(new AimAngles(15, 10)));
    }

    /// <summary>Asks for this aim, and gives the call once both motors were sent to it.</summary>
    private async Task<Task> BeginATurnAsync(int panDegrees, int tiltDegrees)
    {
        var turn = _rig.AimAsync(panDegrees, tiltDegrees, _givingUp.Token);
        await _rig.PassAsync(1);
        _rig.WaitForWrites((2, 2));

        return turn;
    }

    /// <summary>The caller gives up, and the loop finds it in the pass that follows.</summary>
    private async Task GiveUpInTheNextPassAsync()
    {
        await _givingUp.CancelAsync();
        await _rig.PassAsync(1);
    }

    /// <summary>Holds that the caller who gave up hears a cancellation, with no pass going by.</summary>
    private static void AssertGivenUp(Task turn) =>
        Assert.That(() => turn.WaitAsync(HeadRig.Patience), Throws.InstanceOf<OperationCanceledException>());

    /// <summary>
    /// Holds that this turn was let go: it lost the position, with both motors off and nothing sent after its target.
    /// Once steady, the head is found again.
    /// </summary>
    private static async Task AssertLetGoAsync(HeadRig rig, Task turn)
    {
        // It ends in the pass that has just gone by. One held instead stays open, and has sent its pulses by now.
        await Task.WhenAny(turn, Task.Delay(200));
        Assert.That((rig.Pan.Writes.Count, rig.Tilt.Writes.Count), Is.EqualTo((2, 2)));

        Assert.That(await HeadRig.ReasonOfAsync(turn), Is.EqualTo(PartReason.PositionLost));
        Assert.That(rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));

        await rig.PassAsync(HeadRig.PassesToSettle + 1);
        rig.WaitForReason(null);
    }
}
