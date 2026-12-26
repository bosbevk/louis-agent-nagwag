using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Tests.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Motors.Loop;

/// <summary>
/// A motor that stands still close beside its aim has its pulse trimmed onto it, twice at most, and one that stands far
/// from it never has. The pulses are written out, since the pretend motors would follow a wrong one.
/// </summary>
public sealed class HeadTrimTests
{
    private HeadRig _rig = null!;

    /// <summary>A head at rest, facing home, with a driver that hasn't started.</summary>
    [SetUp]
    public void FitTheHead() => _rig = new HeadRig(AimAngles.Home);

    /// <summary>Lets go of the head.</summary>
    [TearDown]
    public async Task LetTheHeadGo() => await _rig.DisposeAsync();

    /// <summary>
    /// A motor that fits badly, by more than half a degree, is brought onto its aim by one trim, and the other motor's
    /// pulse isn't touched.
    /// </summary>
    [Test]
    public async Task AFitOffByMoreThanHalfADegree_IsTrimmedOntoTheAim()
    {
        await _rig.StartAsync();
        _rig.Pan.LandOffBy(-0.8);

        Assert.That(await _rig.TurnAsync(30, 10), Is.Null);
        await _rig.PassAsync(10);

        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(30, 10)));
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833, 1842 }));
        Assert.That(HeadRig.Microseconds(_rig.Tilt), Is.EqualTo(new[] { 1500, 1611 }));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Driving, PulseState.Driving)));
    }

    /// <summary>
    /// On an axis whose pulse falls as its angle rises, a trim towards a larger angle makes the pulse shorter.
    /// </summary>
    [Test]
    public async Task ATrim_FollowsItsOwnAxissCalibration()
    {
        await using var rig = new HeadRig(AimAngles.Home, HeadSamples.Limits(HeadSamples.GearedAxis()));
        await rig.StartAsync();
        rig.Pan.LandOffBy(-0.8);

        Assert.That(await rig.TurnAsync(35, 0), Is.Null);
        Assert.That(HeadRig.Microseconds(rig.Pan), Is.EqualTo(new[] { 1500, 722, 704 }));
        Assert.That(rig.Driver.Aim, Is.EqualTo(new AimAngles(35, 0)));
    }

    /// <summary>
    /// A trim is never smaller than the least a motor answers. On a motor that turns 270 degrees, 0.55 of a degree is
    /// 4 µs, so its pulse is moved by 5.
    /// </summary>
    [Test]
    public async Task ATrim_IsNeverSmallerThanAMotorAnswers()
    {
        var wide = new MotorCalibration(
            new MotorCalibration.Point(0, 0, new PulseWidth(500)),
            new MotorCalibration.Point(270, 3.3, new PulseWidth(2500)),
            firstEndVolts: 0, secondEndVolts: 3.3, homeDegrees: 135);
        await using var rig = new HeadRig(AimAngles.Home, HeadSamples.Limits(wide));
        await rig.StartAsync();
        rig.Pan.LandOffBy(-0.55);

        Assert.That(await rig.TurnAsync(30, 0), Is.Null);
        Assert.That(rig.Pan.Writes, Has.Count.EqualTo(3));
        Assert.That(rig.Pan.Writes[2].Microseconds - rig.Pan.Writes[1].Microseconds, Is.EqualTo(5).Within(0.001));
    }

    /// <summary>
    /// A motor that drifts away as fast as it is trimmed is let go after two trims, and stays where it stands. The turn
    /// fails, the driver says where the head really faces, and a motor that fits lands the next aim.
    /// </summary>
    [Test]
    public async Task AMoveThatCantRoundOntoItsAim_FailsAsTheHeads_AimTheReading()
    {
        await _rig.StartAsync();
        _rig.Pan.LandOffBy(-4);
        var turn = await BeginATurnAsync(30, 10);
        _rig.Pan.DriftBy(-0.6);

        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.BadReadings));
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833, 1878, 1884 }));
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(29, 10)));
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)));

        await _rig.PassAsync(10);
        Assert.That(_rig.Pan.Degrees, Is.EqualTo(29.4).Within(0.001), "ten passes later");

        _rig.Pan.Mend();
        Assert.That(await _rig.TurnAsync(-30, 0), Is.Null, "the next aim");
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(-30, 0)));
    }

    /// <summary>
    /// A motor that stands still far from its aim isn't following its pulse, so nothing is added to it: a jam that let
    /// go would swing the head far past its aim. It has stalled, and is let go on the pulse it had.
    /// </summary>
    [Test]
    public async Task AMotorThatHasntMoved_IsNeverTrimmed()
    {
        await _rig.StartAsync();
        _rig.Pan.Freeze();
        var turn = await BeginATurnAsync(30, 10);

        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.OverCurrent));
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833 }));
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(0, 10)));
    }

    /// <summary>
    /// All of one turn's trims together never take a pulse more than 6 degrees from the aim's own, here 1,900 µs.
    /// </summary>
    [Test]
    public async Task AMovesTrims_NeverTakeAPulseFarFromItsAim()
    {
        await _rig.StartAsync();
        _rig.Pan.LandOffBy(-5);
        var turn = await BeginATurnAsync(30, 10);
        _rig.Pan.DriftBy(-2);

        await _rig.PassUntilSentAsync((4, 2));
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833, 1889, 1900 }));

        // It now stands 9 degrees from its pulse, so it has neither landed nor missed. Each new pulse gave it its whole
        // time to follow, so it stalls half a second after the last, though it was 7 degrees off the one before.
        await _rig.PassAsync(HeadRig.PassesToAStall);
        await HeadRig.StaysOpenAsync(turn, "far from its pulse");
        Assert.That(_rig.Stops, Is.EqualTo((1, 1)), "far from its pulse");
        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.OverCurrent));
        Assert.That(_rig.Pan.Writes, Has.Count.EqualTo(4));
    }

    /// <summary>
    /// Readings of where a motor stood before its trim say nothing of the trim. So one that starts late lands on one
    /// trim, and isn't trimmed again while it hasn't yet moved.
    /// </summary>
    [Test]
    public async Task ReadingsFromBeforeATrim_NeverSettleIt()
    {
        await _rig.StartAsync();
        _rig.Pan.StartLateBy(HeadLimits.Provisional.LoopPeriod * 2);
        _rig.Pan.LandOffBy(-0.8);

        Assert.That(await _rig.TurnAsync(30, 10), Is.Null);
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833, 1842 }));
    }

    /// <summary>
    /// A motor that first stands still beside its aim in the very pass that ends the turn's time is held there, and
    /// isn't trimmed any more.
    /// </summary>
    [Test]
    public async Task AMotorBesideItsAim_AsTheTimeIsUp_IsHeld_NotTrimmed()
    {
        await _rig.StartAsync();
        _rig.Pan.LandOffBy(-0.8);
        var turn = await BeginATurnAsync(30, 10);

        // Every second reading is off up to the fifth pass before the last, so it is steady only in the last.
        await _rig.PassAsync(1);
        _rig.Pan.Wander(2);
        await _rig.PassAsync(HeadRig.PassesToTheMoveBound - 1 - HeadRig.PassesToSettle - 1);
        _rig.Pan.Wander(0);
        await _rig.PassAsync(HeadRig.PassesToSettle);
        Assert.That(_rig.Pan.Writes, Has.Count.EqualTo(2), "a pass early");

        await _rig.PassAsync(1);
        _rig.WaitForWrites((3, 3));
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833, 1824 }));
        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.NoResponse));
    }

    /// <summary>A trim that can't be sent ends the turn as a fault, like any other pulse.</summary>
    [Test]
    public async Task ATrimThatCantBeSent_IsAHeldFault()
    {
        await _rig.StartAsync();
        _rig.Pan.LandOffBy(-0.8);
        var turn = await BeginATurnAsync(30, 10);
        _rig.Pan.FailPulses();

        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.HardwareFault));
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.HardwareFault));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
        Assert.That(_rig.Pan.Writes, Has.Count.EqualTo(3));
    }

    /// <summary>Asks for this aim, and gives the call once both motors were sent to it.</summary>
    private async Task<Task> BeginATurnAsync(int panDegrees, int tiltDegrees)
    {
        var turn = _rig.AimAsync(panDegrees, tiltDegrees);
        await _rig.PassAsync(1);
        _rig.WaitForWrites((2, 2));

        return turn;
    }
}
