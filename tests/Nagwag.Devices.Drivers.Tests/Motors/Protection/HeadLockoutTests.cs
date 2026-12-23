using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Drivers.Tests.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Motors.Protection;

/// <summary>
/// Motors that stall too often lock the head out until its driver starts again. A motor that still has a pulse then is
/// held all the same, unless nobody can say where it stands or what the pulses do.
/// </summary>
public sealed class HeadLockoutTests
{
    /// <summary>
    /// Each of three stalls lets go of its own motor and leaves the other its pulse. The third comes in the middle of a
    /// turn, where the other is still held at the angle it was just read at, and the next aim is refused.
    /// </summary>
    [Test]
    public async Task ThreeStallsInTheWindow_LockTheHeadOut_TheFourthMoveIsRefusedAndWritesNoDuty()
    {
        await using var rig = new HeadRig(AimAngles.Home);
        await rig.StartAsync();
        await StallAsync(rig, AimAxis.Pan);
        await StallAsync(rig, AimAxis.Tilt);
        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.Null, "after two");

        Assert.That(await rig.TurnAsync(0, 0), Is.Null, "a free turn in between");
        var (pan, tilt) = (rig.Pan.Writes.Count, rig.Tilt.Writes.Count);
        rig.Pan.Freeze();
        var third = rig.AimAsync(30, 10);
        await rig.PassAsync(1);
        rig.WaitForWrites((pan + 1, tilt + 1));

        // Every second reading of the tilt is off from here, and the one in the pass of the stall is.
        await rig.PassAsync(1);
        rig.Tilt.Wander(3);
        await rig.PassAsync(HeadRig.PassesToAStall);
        rig.WaitForReason(PartReason.ProtectionLockout);
        rig.Tilt.Mend();
        Assert.That(await rig.FinishTurnAsync(third), Is.EqualTo(PartReason.OverCurrent));
        Assert.That(HeadRig.Microseconds(rig.Pan)[pan..], Is.EqualTo(new[] { 1833 }));
        Assert.That(HeadRig.Microseconds(rig.Tilt)[tilt..], Is.EqualTo(new[] { 1611, 1644 }));

        Assert.That(await rig.ReasonOfAimAsync(10, 0), Is.EqualTo(PartReason.ProtectionLockout), "the fourth");
        await rig.PassAsync(HeadRig.PassesToSettle * 2);
        Assert.That((rig.Pan.Writes.Count, rig.Tilt.Writes.Count), Is.EqualTo((pan + 1, tilt + 2)));
        Assert.That(rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)), "with the head locked out");
        Assert.That(rig.Journal.WaitForTurns(4)[^1].Finding, Is.EqualTo(HeadFinding.TurnStalled));
    }

    /// <summary>
    /// A stall counts once, however long the motor stands off afterwards, whether it came in a hold or as a small jam
    /// in a turn. So a head that one stall locks out is locked out, and one that takes two isn't.
    /// </summary>
    [Test]
    public async Task AStall_CountsOnce([Values(1, 2)] int stallsToLockout, [Values] bool inATurn)
    {
        await using var rig = RigThatLocksOutAt(stallsToLockout);
        await rig.StartAsync();

        if (inATurn)
        {
            rig.Pan.JamAt(27.5);
            Assert.That(await rig.TurnAsync(30, 10), Is.EqualTo(PartReason.OverCurrent));
        }
        else
        {
            await StallAsync(rig, AimAxis.Pan);
        }

        await rig.PassAsync(HeadRig.PassesToAStall * 2);
        PartReason? expected = stallsToLockout is 1 ? PartReason.ProtectionLockout : null;
        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.EqualTo(expected));
    }

    /// <summary>Two motors that stall in the same pass are two stalls.</summary>
    [Test]
    public async Task BothMotorsStalling_CountTwice()
    {
        await using var rig = RigThatLocksOutAt(2);
        await rig.StartAsync();
        foreach (var servo in new[] { rig.Pan, rig.Tilt }) servo.Freeze();

        Assert.That(await rig.TurnAsync(30, 10), Is.EqualTo(PartReason.OverCurrent));

        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.ProtectionLockout));
        Assert.That(rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
    }

    /// <summary>
    /// A stall counts even when the other motor couldn't be held for a wrong reading. The call says the lost position,
    /// which ended it. Health says the lockout at once, and goes on saying it once the head stands steady again.
    /// </summary>
    [Test]
    public async Task AStallThatLosesThePosition_IsStillCounted()
    {
        await using var rig = RigThatLocksOutAt(1);
        await rig.StartAsync();
        rig.Pan.Freeze();
        var turn = await rig.BeginATurnAsync();
        await rig.PassAsync(HeadRig.PassesToAStall);

        rig.Tilt.MisreadOnceAs(30);
        Assert.That(await rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.PositionLost));
        Assert.That(rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.ProtectionLockout), "at once");

        await rig.PassAsync(HeadRig.PassesToSettle + 2);
        rig.WaitForReason(PartReason.ProtectionLockout);
    }

    /// <summary>
    /// A motor that still holds a locked-out head is let go in the pass that loses the position, whether its angle
    /// can't be read or its power is gone. Health and a refused aim go on saying the lockout, which only a new driver
    /// ends, and say the loss beside it for as long as it lasts.
    /// </summary>
    [Test]
    public async Task ALockedOutHead_ThatIsLost_IsLetGoAllTheSame([Values] bool losesItsPower)
    {
        await using var rig = RigThatLocksOutAt(1);
        await rig.StartAsync();
        await StallAsync(rig, AimAxis.Pan);
        await rig.PassAsync(HeadRig.PassesToSettle * 2);
        Assert.That(rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)), "locked out, and not lost");

        if (losesItsPower) rig.Switch.StickOpen();
        else rig.Tilt.FailReads();
        await rig.PassAsync(1);

        Assert.That(rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)), "in the pass that lost it");
        await AssertLockedOutAsync(PartReason.PositionLost, "while it is lost");

        rig.Switch.Mend();
        rig.Tilt.Mend();
        await rig.PassAsync(HeadRig.PassesFromPowerToSteady + HeadRig.PassesToTheBound);
        await AssertLockedOutAsync(null, "once it stands steady again");
        return;

        async Task AssertLockedOutAsync(PartReason? beside, string when)
        {
            var lockedOut = new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable,
                PartReason.ProtectionLockout, beside);
            var health = await rig.Driver.CheckHealthAsync(CancellationToken.None);
            Assert.That(health.Single(part => part.Part is DevicePart.HeadPosition), Is.EqualTo(lockedOut), when);

            var refused = Assert.ThrowsAsync<PartFailedException>(() => rig.AimAsync(0, 0));
            Assert.That((refused.Reason, refused.Beside), Is.EqualTo((PartReason.ProtectionLockout, beside)), when);
        }
    }

    /// <summary>
    /// A stall in the very pass that finds the other motor too warm lets go of both, and the warm one gets no pulse to
    /// hold it first. The call says the stall, which is counted.
    /// </summary>
    [Test]
    public async Task AStallOnOneAxis_WithTheOtherTooWarm_LetsGoOfBoth_AndIsCounted()
    {
        await using var rig = RigThatLocksOutAt(1);
        await rig.StartAsync();

        // The tilt's probe is asked before the turn begins, and answers in the pass of the stall.
        var hung = rig.TiltProbe.HangRead();
        await rig.NextRoundAsync();
        rig.TiltProbe.Show(55);
        rig.Pan.Freeze();
        var turn = await rig.BeginATurnAsync();
        await rig.PassAsync(HeadRig.PassesToAStall);
        rig.AssertBothHold("a pass early");

        await rig.AnswerAsync(hung);
        Assert.That(rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
        AssertNoHoldWasSent(rig);

        Assert.That(await rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.OverCurrent));
        Assert.That(rig.Journal.WaitForTurns(1).Single().Finding, Is.EqualTo(HeadFinding.TurnStalled));
        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.ProtectionLockout));
    }

    /// <summary>
    /// A motor that stalls in the very pass that finds it too warm has stalled, and is counted. Its warmth never hides
    /// that, and the other motor is held.
    /// </summary>
    [Test]
    public async Task AStall_OfAMotorFoundTooWarm_IsStillCounted()
    {
        await using var rig = RigThatLocksOutAt(1);
        await rig.StartAsync();

        // The pan's probe is asked before the turn begins, and answers in the pass of the stall.
        var hung = rig.PanProbe.HangRead();
        await rig.NextRoundAsync();
        rig.PanProbe.Show(55);
        rig.Pan.Freeze();
        var turn = await rig.BeginATurnAsync();
        await rig.PassAsync(HeadRig.PassesToAStall);
        rig.AssertBothHold("a pass early");

        await rig.AnswerAsync(hung);
        Assert.That(rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)));
        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.ProtectionLockout));
        Assert.That(await rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.OverCurrent));
    }

    /// <summary>The head is locked out from the moment of the stall, even while that motor's stop hangs.</summary>
    [Test]
    public async Task AStopThatHangs_FindsTheHeadLockedOutAlready()
    {
        await using var rig = RigThatLocksOutAt(1);
        await rig.StartAsync();
        rig.Pan.Freeze();
        var turn = await rig.BeginATurnAsync();
        await rig.PassAsync(HeadRig.PassesToAStall);

        // The pass of the stall doesn't end while its stop hangs, so the clock is moved without waiting for it.
        var hung = rig.Pan.HangWrite();
        rig.Clock.Advance(HeadLimits.Provisional.LoopPeriod);
        await Task.WhenAny(hung.Reached, Task.Delay(HeadRig.Patience));
        var reason = rig.Driver.State.CheckPosition().Reason;
        hung.LetGo();

        Assert.That(hung.Reached.IsCompleted, Is.True, "The stop that hangs was never told.");
        Assert.That(reason, Is.EqualTo(PartReason.ProtectionLockout));
        Assert.That(await rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.OverCurrent));
    }

    /// <summary>
    /// Stalls that the window has left behind no longer count, so a third after them locks nothing out. It counts
    /// itself, and two more soon after it do lock the head out.
    /// </summary>
    [Test]
    public async Task TwoStalls_ThenTheWindowPasses_AThirdStallDoesNotLock()
    {
        await using var rig = RigThatLocksOutAt(3, TimeSpan.FromSeconds(5));
        await rig.StartAsync();
        await StallAsync(rig, AimAxis.Pan);
        await StallAsync(rig, AimAxis.Pan);

        // Five seconds of passes, so the head is watched all along and never lost.
        await rig.PassAsync(100);
        await StallAsync(rig, AimAxis.Pan);
        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.Null, "the third");

        await StallAsync(rig, AimAxis.Tilt);
        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.Null, "the fourth");
        await StallAsync(rig, AimAxis.Pan);
        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.ProtectionLockout), "the fifth");
    }

    /// <summary>
    /// A head that is locked out stays so, however steady it stands, whether the caller of the stalled turn gives up or
    /// that of the next aim does, and though a motor gets too warm and is cool again. No pulse is sent for any of it.
    /// </summary>
    [Test]
    public async Task Lockout_SurvivesCoolReadingsAndCancellations()
    {
        await using var rig = RigThatLocksOutAt(1);
        using var givingUp = new CancellationTokenSource();
        await rig.StartAsync();
        rig.Pan.Freeze();
        var turn = await rig.BeginATurnAsync(givingUp.Token);
        await rig.PassAsync(HeadRig.PassesToAStall);
        await rig.PassAsync(1);
        rig.WaitForReason(PartReason.ProtectionLockout);

        await givingUp.CancelAsync();
        rig.Pan.Mend();
        Assert.That(await rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.OverCurrent));
        Assert.That(() => rig.AimAsync(0, 0, givingUp.Token), Throws.InstanceOf<OperationCanceledException>());

        var writes = (rig.Pan.Writes.Count, rig.Tilt.Writes.Count);
        await rig.PassAsync(HeadRig.PassesToTheBound * 2);
        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.ProtectionLockout));

        foreach (double celsius in new[] { 45, 44.9375 })
        {
            rig.PanProbe.Show(celsius);
            await rig.NextRoundAsync();
            Assert.That(rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.ProtectionLockout),
                $"at {celsius}");
        }

        Assert.That(await rig.ReasonOfAimAsync(0, 0), Is.EqualTo(PartReason.ProtectionLockout));
        await rig.PassAsync(HeadRig.PassesToSettle);
        Assert.That((rig.Pan.Writes.Count, rig.Tilt.Writes.Count), Is.EqualTo(writes));
    }

    /// <summary>The count and the lockout live in memory, so a new driver on these motors turns them again.</summary>
    [Test]
    public async Task ANewDriver_StartsUnlocked()
    {
        await using var rig = RigThatLocksOutAt(1);
        await rig.StartAsync();
        await StallAsync(rig, AimAxis.Pan);
        rig.WaitForReason(PartReason.ProtectionLockout);
        await rig.Driver.StopAsync(CancellationToken.None);

        await using var next = rig.DriverOn(rig.Clock);
        Assert.That(await rig.FinishAsync(next.QualifyAsync(CancellationToken.None)), Is.Null, "its start");

        var turn = next.AimAtAsync(new AimAngles(20, 0), CancellationToken.None);
        Assert.That(await rig.FinishTurnAsync(turn), Is.Null, "its turn");
        Assert.That(next.Aim, Is.EqualTo(new AimAngles(20, 0)));
    }

    /// <summary>
    /// Health says the lockout of the head's position, and never of the motors' supply, which has done nothing wrong.
    /// </summary>
    [Test]
    public async Task Lockout_IsAFaultOfTheHead_InHealth()
    {
        await using var rig = RigThatLocksOutAt(1);
        await rig.StartAsync();
        await StallAsync(rig, AimAxis.Tilt);

        var health = await rig.Driver.CheckHealthAsync(CancellationToken.None);

        var lockedOut = new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable,
            PartReason.ProtectionLockout);
        Assert.That(health, Is.EqualTo(new[] { lockedOut, PartHealth.Ok(DevicePart.ServoSupply) }));
    }

    /// <summary>
    /// A head whose position was lost in the very pass that finds its caller gone isn't held: both motors are let go,
    /// and no pulse is sent.
    /// </summary>
    [Test]
    public async Task AHold_IsRefused_OfAHeadThatIsLost()
    {
        await using var rig = new HeadRig(AimAngles.Home);
        using var givingUp = new CancellationTokenSource();
        await rig.StartAsync();
        var turn = await rig.BeginATurnAsync(givingUp.Token);

        rig.Tilt.FailReads();
        await givingUp.CancelAsync();

        Assert.That(await rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.PositionLost));
        Assert.That(rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
        AssertNoHoldWasSent(rig);
    }

    /// <summary>A head marked as stopped isn't held for a caller who gives up after it: no pulse is sent.</summary>
    [Test]
    public async Task AHold_IsRefused_OfAHeadThatIsStopped()
    {
        await using var rig = new HeadRig(AimAngles.Home);
        using var givingUp = new CancellationTokenSource();
        await rig.StartAsync();
        var turn = await rig.BeginATurnAsync(givingUp.Token);

        rig.Driver.State.MarkStopped();
        await givingUp.CancelAsync();

        Assert.That(await rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.ProtectionLockout));
        AssertNoHoldWasSent(rig);
        Assert.That(rig.Journal.WaitForTurns(1).Single().Finding, Is.EqualTo(HeadFinding.TurnStopped));
    }

    /// <summary>
    /// When the stall that locks the head out comes with a motor that can't be stopped, the other motor is let go
    /// instead of held. Health says the lockout, which hides the motor nobody knows of.
    /// </summary>
    [Test]
    public async Task AHold_IsRefused_WithAMotorUnknown()
    {
        await using var rig = RigThatLocksOutAt(1);
        await rig.StartAsync();
        rig.Pan.Freeze();
        var turn = await rig.BeginATurnAsync();
        await rig.PassAsync(HeadRig.PassesToAStall);
        rig.Pan.FailWrites();

        Assert.That(await rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.ProtectionLockout));
        Assert.That(rig.Pulses, Is.EqualTo((PulseState.Unknown, PulseState.Off)));
        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.ProtectionLockout));
        AssertNoHoldWasSent(rig);
        Assert.That(rig.Journal.WaitForTurns(1).Single().Finding, Is.EqualTo(HeadFinding.TurnLockedOut));
    }

    /// <summary>
    /// A head at rest, facing home, that this many stalls lock out, within the usual window or this one.
    /// </summary>
    private static HeadRig RigThatLocksOutAt(int stalls, TimeSpan? window = null) =>
        new(AimAngles.Home, HeadSamples.Limits(stallsToLockout: stalls, stallWindow: window));

    /// <summary>
    /// Holds the head at home, turns this motor away by hand until it is let go, and then lets it be. The other motor
    /// keeps the pulse it has.
    /// </summary>
    private static async Task StallAsync(HeadRig rig, AimAxis axis)
    {
        Assert.That(await rig.TurnAsync(0, 0), Is.Null, "home first");
        var other = rig.MotorOf(axis is AimAxis.Pan ? AimAxis.Tilt : AimAxis.Pan);
        int writes = other.Writes.Count;
        var (pan, tilt) = rig.Stops;

        rig.MotorOf(axis).TurnByHandTo(10);
        await rig.PassAsync(HeadRig.PassesToAStall);
        await rig.PassAsync(1);
        rig.WaitForStops(axis is AimAxis.Pan ? (pan + 1, tilt) : (pan, tilt + 1));

        rig.MotorOf(axis).Mend();
        Assert.That(rig.MotorOf(axis).Pulse, Is.Null);
        Assert.That(other.Pulse?.Microseconds, Is.EqualTo(1500).Within(0.001));
        Assert.That(other.Writes, Has.Count.EqualTo(writes));
    }

    /// <summary>Holds that each motor was sent its two pulses of the turn, and none after them.</summary>
    private static void AssertNoHoldWasSent(HeadRig rig)
    {
        Assert.That(HeadRig.Microseconds(rig.Pan), Is.EqualTo(new[] { 1500, 1833 }));
        Assert.That(HeadRig.Microseconds(rig.Tilt), Is.EqualTo(new[] { 1500, 1611 }));
    }
}
