using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;

namespace Nagwag.Devices.Drivers.Tests.Motors.Protection;

/// <summary>
/// A motor that stands too far from its pulse for too long has stalled and is let go, in a turn and in a hold. The
/// other motor holds the head.
/// </summary>
public sealed class HeadStallTests
{
    private HeadRig _rig = null!;

    /// <summary>A head at rest, facing home, with a driver that hasn't started.</summary>
    [SetUp]
    public void FitTheHead() => _rig = new HeadRig(AimAngles.Home);

    /// <summary>Lets go of the head.</summary>
    [TearDown]
    public async Task LetTheHeadGo() => await _rig.DisposeAsync();

    /// <summary>
    /// A motor that is turned by hand more than 6 degrees from its pulse and kept there is let go after half a second,
    /// and not a pass before. The other keeps its pulse, and the head stays well.
    /// </summary>
    [TestCase(AimAxis.Pan, 16.1, 2, 1)]
    [TestCase(AimAxis.Tilt, -1.1, 1, 2)]
    public async Task AMotorOffItsPulse_StallsOnlyPastTheBand_AndOnlyForTheTime(
        AimAxis turned, double turnedTo, int panStops, int tiltStops)
    {
        await HoldAtAsync(10, 5);

        _rig.MotorOf(turned).TurnByHandTo(turnedTo);
        await _rig.PassAsync(HeadRig.PassesToAStall);
        await AssertBothHoldAsync("a pass early");

        await _rig.PassAsync(1);
        _rig.WaitForStops((panStops, tiltStops));
        Assert.That(_rig.Driver.State.PulseOf(turned), Is.EqualTo(PulseState.Off));
        Assert.That(_rig.Driver.State.PulseOf(OtherThan(turned)), Is.EqualTo(PulseState.Driving));
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo((2, 2)));
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null);
    }

    /// <summary>
    /// A motor that is kept off its pulse by less than 6 degrees goes on holding, however long it takes.
    /// </summary>
    [Test]
    public async Task AMotorJustOffItsPulse_NeverStalls()
    {
        await HoldAtAsync(10, 5);

        _rig.Pan.TurnByHandTo(15.9);
        await _rig.PassAsync(HeadRig.PassesToAStall * 2);

        await AssertBothHoldAsync("after a second");
    }

    /// <summary>
    /// The half second is one unbroken stretch: a motor that comes back in between, for one pass here, has begun
    /// again.
    /// </summary>
    [Test]
    public async Task AMotorOffItsPulse_ThatComesBackInBetween_HasntStalled()
    {
        await HoldAtAsync(10, 5);

        _rig.Pan.TurnByHandTo(16.1);
        await _rig.PassAsync(HeadRig.PassesToAStall - 1);
        _rig.Pan.TurnByHandTo(10);
        await _rig.PassAsync(1);
        _rig.Pan.TurnByHandTo(16.1);
        await _rig.PassAsync(HeadRig.PassesToAStall - 1);

        await AssertBothHoldAsync("after twice 0.4 seconds");
    }

    /// <summary>A motor with no pulse can be turned by hand as far as anyone likes, and is told nothing.</summary>
    [Test]
    public async Task ALimpMotor_TurnedByHand_CantStall()
    {
        await _rig.StartAsync();

        _rig.Pan.TurnByHandTo(10);
        await _rig.PassAsync(HeadRig.PassesToAStall * 2);

        await Task.Delay(50);
        Assert.That(_rig.Stops, Is.EqualTo((1, 1)));
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null);
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(10, 0)));
    }

    /// <summary>
    /// A small jam that two trims have pushed 7.5 degrees from the motor's pulse is a stall, counted from the last
    /// trim. The motor is let go, the other holds, and the call fails once the head stands still.
    /// </summary>
    [Test]
    public async Task ASmallJam_GrowsPastTheBandAsItIsTrimmed()
    {
        await _rig.StartAsync();
        _rig.Pan.JamAt(27.5);
        var turn = _rig.AimAsync(30, 10);
        await _rig.PassUntilSentAsync((4, 2));

        await _rig.PassAsync(HeadRig.PassesToAStall);
        await HeadRig.StaysOpenAsync(turn, "a pass early");
        Assert.That(_rig.Stops, Is.EqualTo((1, 1)), "a pass early");

        await _rig.PassAsync(1);
        _rig.WaitForStops((2, 1));
        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.OverCurrent));
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833, 1861, 1889 }));
        Assert.That(HeadRig.Microseconds(_rig.Tilt), Is.EqualTo(new[] { 1500, 1611, 1611 }));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)));
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(28, 10)));
    }

    /// <summary>
    /// A motor that fits 4 degrees off is brought onto its aim by one trim. It then stands 4 degrees from its pulse
    /// for good, and that is no stall.
    /// </summary>
    [Test]
    public async Task AFitOffByFourDegrees_IsTrimmed_NeverAStall()
    {
        await _rig.StartAsync();
        _rig.Pan.LandOffBy(-4);

        Assert.That(await _rig.TurnAsync(30, 10), Is.Null);
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833, 1878 }));

        await _rig.PassAsync(HeadRig.PassesToAStall * 2);
        await Task.Delay(50);
        Assert.That(_rig.Stops, Is.EqualTo((1, 1)));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Driving, PulseState.Driving)));
    }

    /// <summary>
    /// A turn whose motor stalls fails as too much current, with that motor off. The head stays well, and the next
    /// turn starts the motor again from where it stands.
    /// </summary>
    [Test]
    public async Task OneStall_FailsItsCall_AndTheNextRequestPassesOnceSettled()
    {
        await _rig.StartAsync();
        _rig.Pan.Freeze();

        Assert.That(await _rig.TurnAsync(30, 10), Is.EqualTo(PartReason.OverCurrent));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)));
        Assert.That(_rig.Pan.Pulse, Is.Null);
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null);

        _rig.Pan.Mend();
        Assert.That(await _rig.TurnAsync(20, 0), Is.Null, "the next aim");
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833, 1500, 1722 }));
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(20, 0)));
    }

    /// <summary>
    /// After a stall in a hold the head has its usual second to stand still again. One that sags on is lost then, and
    /// is well again only once it stands still.
    /// </summary>
    [Test]
    public async Task AStallInAHold_IsWellAgain_OnlyOnceTheHeadStandsStill()
    {
        await HoldAtAsync(10, 5);
        _rig.Pan.JamAt(17);
        _rig.Pan.SagWhenLimpBy(-10);
        await _rig.PassAsync(HeadRig.PassesToAStall + 1);
        _rig.WaitForStops((2, 1));

        await _rig.PassAsync(HeadRig.PassesToTheBound - 1);
        await Task.Delay(50);
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null, "a pass early");
        await _rig.PassAsync(1);
        _rig.WaitForReason(PartReason.PositionLost);

        _rig.Pan.Mend();
        await _rig.PassAsync(HeadRig.PassesToSettle + 1);
        _rig.WaitForReason(null);
        Assert.That(await _rig.TurnAsync(20, 0), Is.Null, "the next aim");
    }

    /// <summary>
    /// When one motor stalls in a turn, the other is held where it was just read, not at its target. The call stays
    /// open for as long as that one still changes, and nothing is sent after it.
    /// </summary>
    [Test]
    public async Task AStallOnOneAxis_HoldsTheOther_AndTheCallEndsOnlyOnceBothAreSteady()
    {
        await _rig.StartAsync();
        _rig.Pan.Freeze();
        var turn = await BeginATurnAsync();

        // Every second reading of the tilt is off from here, and the one in the pass of the stall is.
        await _rig.PassAsync(1);
        _rig.Tilt.Wander(3);
        await _rig.PassAsync(HeadRig.PassesToAStall - 1);
        await HeadRig.StaysOpenAsync(turn, "a pass early");
        Assert.That(_rig.Stops, Is.EqualTo((1, 1)), "a pass early");
        await _rig.PassAsync(1);
        _rig.WaitForWrites((2, 3));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)));

        await _rig.PassAsync(2);
        _rig.Tilt.Wander(0);
        await _rig.PassAsync(HeadRig.PassesToSettle);
        await HeadRig.StaysOpenAsync(turn, "with the tilt not yet still for long enough");
        await _rig.PassAsync(1);

        Assert.That(await HeadRig.ReasonOfAsync(turn), Is.EqualTo(PartReason.OverCurrent));
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(0, 13)));
        await _rig.PassAsync(3);
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833 }));
        Assert.That(HeadRig.Microseconds(_rig.Tilt), Is.EqualTo(new[] { 1500, 1611, 1644 }));
    }

    /// <summary>
    /// The other motor is never held at a reading that can't be true. When the one in the pass of the stall is wrong,
    /// both are let go, and the call says the position is lost.
    /// </summary>
    [Test]
    public async Task AStallOnOneAxis_WithTheOtherMisread_LosesThePosition()
    {
        await _rig.StartAsync();
        _rig.Pan.Freeze();
        var turn = await BeginATurnAsync();
        await _rig.PassAsync(HeadRig.PassesToAStall);
        await HeadRig.StaysOpenAsync(turn, "a pass early");

        _rig.Tilt.MisreadOnceAs(30);
        await _rig.PassAsync(1);

        // It ends in the pass that has just gone by. A tilt held instead has sent its pulse by now.
        await Task.WhenAny(turn, Task.Delay(200));
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo((2, 2)));
        Assert.That(await HeadRig.ReasonOfAsync(turn), Is.EqualTo(PartReason.PositionLost));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
    }

    /// <summary>
    /// A motor that was let go and sags on, though the held one stands still, loses the position a second after the
    /// stall. Both are let go, and the next aim is refused.
    /// </summary>
    [Test]
    public async Task ALimpAxisThatDoesntSettle_LosesThePosition_AndStopsBothPulses()
    {
        await _rig.StartAsync();
        _rig.Pan.JamAt(5);
        _rig.Pan.SagWhenLimpBy(10);
        var turn = await BeginATurnAsync();
        await _rig.PassAsync(HeadRig.PassesToAStall + 1);
        _rig.WaitForWrites((2, 3));

        await _rig.PassAsync(HeadRig.PassesToTheBound - 1);
        await HeadRig.StaysOpenAsync(turn, "a pass early");
        await _rig.PassAsync(1);

        Assert.That(await HeadRig.ReasonOfAsync(turn), Is.EqualTo(PartReason.PositionLost));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
        Assert.That(await _rig.ReasonOfAimAsync(10, 0), Is.EqualTo(PartReason.PositionLost), "the next aim");
    }

    /// <summary>
    /// An aim that still waits for a steady head when a motor stalls fails with the stall, and nothing is sent for it.
    /// The other motor keeps the pulse it has.
    /// </summary>
    [Test]
    public async Task AStallWhileATurnWaits_FailsIt_AndSendsNothing()
    {
        await HoldAtAsync(10, 5);
        _rig.Pan.TurnByHandTo(20);
        _rig.Tilt.Wander(2);
        await _rig.PassAsync(HeadRig.PassesToAStall - 1);
        var turn = _rig.AimAsync(0, 0);
        await _rig.PassAsync(1);
        await HeadRig.StaysOpenAsync(turn, "a pass early");

        await _rig.PassAsync(1);
        _rig.WaitForStops((2, 1));
        _rig.Tilt.Mend();

        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.OverCurrent));
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo((2, 2)));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)));
    }

    /// <summary>
    /// A motor that stalls while a turn its caller gave up on still ends is let go, and the caller hears its own
    /// cancellation all the same. The other motor keeps the pulse of the hold.
    /// </summary>
    [Test]
    public async Task AStallWhileATurnEnds_LeavesItItsOwnEnd()
    {
        await _rig.StartAsync();
        using var givingUp = new CancellationTokenSource();
        var turn = _rig.AimAsync(30, 10, givingUp.Token);
        await _rig.PassUntilSentAsync((2, 2));
        await givingUp.CancelAsync();
        await _rig.PassUntilSentAsync((3, 3));

        // The tilt keeps the head from standing still until the pan has stalled.
        _rig.Pan.TurnByHandTo(35);
        _rig.Tilt.Wander(2);
        await _rig.PassAsync(HeadRig.PassesToAStall + 1);
        _rig.WaitForStops((2, 1));
        _rig.Tilt.Mend();

        await _rig.PassAsync(HeadRig.PassesToSettle + 1);
        Assert.That(() => turn.WaitAsync(HeadRig.Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)));
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo((3, 3)));
    }

    /// <summary>Starts the head and turns it here, where both motors then hold it.</summary>
    private async Task HoldAtAsync(int panDegrees, int tiltDegrees)
    {
        await _rig.StartAsync();
        Assert.That(await _rig.TurnAsync(panDegrees, tiltDegrees), Is.Null);
    }

    /// <summary>Asks for pan 30 and tilt 10, and gives the call once both motors were sent there.</summary>
    private async Task<Task> BeginATurnAsync()
    {
        var turn = _rig.AimAsync(30, 10);
        await _rig.PassAsync(1);
        _rig.WaitForWrites((2, 2));

        return turn;
    }

    /// <summary>
    /// Holds that both motors still have the pulses of their turn, given a moment in which a wrong stop would come.
    /// </summary>
    private async Task AssertBothHoldAsync(string when)
    {
        await Task.Delay(50);
        Assert.That(_rig.Stops, Is.EqualTo((1, 1)), when);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Driving, PulseState.Driving)), when);
    }

    /// <summary>The other of the head's two axes.</summary>
    private static AimAxis OtherThan(AimAxis axis) => axis is AimAxis.Pan ? AimAxis.Tilt : AimAxis.Pan;
}
