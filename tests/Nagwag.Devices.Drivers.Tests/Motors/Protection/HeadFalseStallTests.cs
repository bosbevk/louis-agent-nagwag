using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Tests.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Motors.Protection;

/// <summary>
/// What looks a little like a stall and is none lets go of no motor for it, and is never counted. One stall alone would
/// lock this head out, so a wrong count shows at once.
/// </summary>
public sealed class HeadFalseStallTests
{
    private HeadRig _rig = null!;

    /// <summary>A head at rest, facing home, that its first stall locks out.</summary>
    [SetUp]
    public void FitTheHead() => _rig = new HeadRig(AimAngles.Home, HeadSamples.Limits(stallsToLockout: 1));

    /// <summary>Lets go of the head.</summary>
    [TearDown]
    public async Task LetTheHeadGo() => await _rig.DisposeAsync();

    /// <summary>
    /// A motor that is kept off its pulse by less than 6 degrees goes on holding, however long it takes.
    /// </summary>
    [Test]
    public async Task AMotorJustOffItsPulse_NeverStalls()
    {
        await HoldAtAsync(10, 5);

        _rig.Pan.TurnByHandTo(15.9);
        await _rig.PassAsync(HeadRig.PassesToAStall * 2);

        _rig.AssertBothHold("after a second");
        AssertNoneCounted();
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

        _rig.AssertBothHold("after twice 0.4 seconds");
        AssertNoneCounted();
    }

    /// <summary>A motor with no pulse can be turned by hand as far as anyone likes, and is told nothing.</summary>
    [Test]
    public async Task ALimpMotor_TurnedByHand_CantStall()
    {
        await _rig.StartAsync();

        _rig.Pan.TurnByHandTo(10);
        await _rig.PassAsync(HeadRig.PassesToAStall * 2);

        Assert.That(_rig.Stops, Is.EqualTo((1, 1)));
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(10, 0)));
        AssertNoneCounted();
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
        _rig.AssertBothHold("after a second");
        AssertNoneCounted();
    }

    /// <summary>
    /// A jam that two trims leave only 4.5 degrees from the motor's pulse is a turn that missed, and not a stall. The
    /// motor is let go for that, and nothing is counted.
    /// </summary>
    [Test]
    public async Task AJamJustBesideItsAim_IsAMiss_NeverAStall()
    {
        await _rig.StartAsync();
        _rig.Pan.JamAt(28.5);

        Assert.That(await _rig.TurnAsync(30, 10), Is.EqualTo(PartReason.BadReadings));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)));

        await _rig.PassAsync(HeadRig.PassesToAStall * 2);
        AssertNoneCounted();
    }

    /// <summary>
    /// A motor's angle that can't be read in the pass its half second is up says nothing of where it stands now. Both
    /// motors are let go for the lost position, and no stall is counted.
    /// </summary>
    [TestCase(AimAxis.Pan)]
    [TestCase(AimAxis.Tilt)]
    public async Task AMotorThatCantBeRead_AsItsTimeIsUp_HasntStalled(AimAxis unread)
    {
        await _rig.StartAsync();
        _rig.Pan.Freeze();
        var turn = await _rig.BeginATurnAsync();
        await _rig.PassAsync(HeadRig.PassesToAStall);
        await HeadRig.StaysOpenAsync(turn, "a pass early");

        _rig.MotorOf(unread).FailReads();
        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.PositionLost));

        _rig.MotorOf(unread).Mend();
        await FindTheHeadAgainAsync();
        AssertNoneCounted();
    }

    /// <summary>
    /// A loop that stood still for as long as a stall takes saw nothing of what the motor did meanwhile, whether its
    /// power went in that time or not. The position is lost, and no stall is counted.
    /// </summary>
    [TestCase(1.1)]
    [TestCase(0.55)]
    public async Task ALoopThatStoodStill_CountsNoStall(double seconds)
    {
        await HoldAtAsync(10, 5);
        _rig.Pan.TurnByHandTo(20);
        await _rig.PassAsync(1);

        _rig.Clock.Advance(TimeSpan.FromSeconds(seconds));
        _rig.WaitForReason(PartReason.PositionLost);

        await FindTheHeadAgainAsync();
        AssertNoneCounted();
    }

    /// <summary>Starts the head and turns it here, where both motors then hold it.</summary>
    private async Task HoldAtAsync(int panDegrees, int tiltDegrees)
    {
        await _rig.StartAsync();
        Assert.That(await _rig.TurnAsync(panDegrees, tiltDegrees), Is.Null);
    }

    /// <summary>
    /// Lets passes go by until a head that was lost has stood steady again, its motors' power gone for a while too.
    /// </summary>
    private async Task FindTheHeadAgainAsync()
    {
        await _rig.PassAsync(HeadRig.PassesFromPowerToSteady + 3);
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Not.EqualTo(PartReason.PositionLost));
    }

    /// <summary>Holds that no stall was counted: the head may still turn.</summary>
    private void AssertNoneCounted() => Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null);
}
