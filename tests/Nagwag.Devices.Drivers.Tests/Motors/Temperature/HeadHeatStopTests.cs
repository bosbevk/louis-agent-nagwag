using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Drivers.Tests.Motors.Hardware;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors.Temperature;

/// <summary>
/// A motor that gets too warm, or whose probe can't be read, is let go while it holds or turns the head. The other one
/// holds the head, and none of it is a stall: a single one would lock this head out, so a wrong count shows at once.
/// </summary>
public sealed class HeadHeatStopTests
{
    private HeadRig _rig = null!;
    private HungCall? _hung;

    /// <summary>A head that is ready, facing home, with neither motor given a pulse yet.</summary>
    [SetUp]
    public async Task StartTheHead()
    {
        _hung = null;
        _rig = new HeadRig(AimAngles.Home, HeadSamples.Limits(stallsToLockout: 1));
        Assert.That(await _rig.StartAsync(), Is.Null);
    }

    /// <summary>Lets go of a read that still hangs, and of the head.</summary>
    [TearDown]
    public async Task LetTheHeadGo()
    {
        _hung?.LetGo();
        await _rig.DisposeAsync();
    }

    /// <summary>
    /// A motor that holds the head is let go at its heat limit exactly, and one step of its probe below that it isn't.
    /// The other keeps its pulse, and the next aim is refused.
    /// </summary>
    [TestCase(AimAxis.Pan, 2, 1)]
    [TestCase(AimAxis.Tilt, 1, 2)]
    public async Task TooWarm_StopsThatMotorsPulse(AimAxis warm, int panStops, int tiltStops)
    {
        await HoldAsync();

        _rig.ProbeOf(warm).Show(44.9375);
        await _rig.NextRoundAsync();
        _rig.AssertBothHold("just below the limit");
        Assert.That(await _rig.TurnAsync(12, 6), Is.Null, "an aim just below the limit");

        _rig.ProbeOf(warm).Show(45);
        await _rig.NextRoundAsync();
        await AssertOnlyThisOneIsOffAsync(warm, (panStops, tiltStops), PartReason.Overheated);
    }

    /// <summary>
    /// A motor whose probe gives a fault is let go just the same, since nobody knows how warm it is, and the head says
    /// that probe's reason.
    /// </summary>
    [TestCase(AimAxis.Pan, 2, 1, TemperatureFault.LineDead, PartReason.NoResponse)]
    [TestCase(AimAxis.Tilt, 1, 2, TemperatureFault.CheckFailed, PartReason.BadReadings)]
    public async Task UnreadableProbe_StopsThatMotorsPulse(
        AimAxis unread, int panStops, int tiltStops, TemperatureFault fault, PartReason reason)
    {
        await HoldAsync();

        _rig.ProbeOf(unread).Refuse(fault);
        await _rig.NextRoundAsync();

        await AssertOnlyThisOneIsOffAsync(unread, (panStops, tiltStops), reason);
    }

    /// <summary>
    /// The pan is let go for its heat in the next pass, though the tilt's probe gives no answer after it. The tilt goes
    /// on holding until the last whole round is too old.
    /// </summary>
    [Test]
    public async Task TooWarm_StopsThatMotorsPulse_ThoughTheOthersProbeIsSilent()
    {
        await HoldAsync();
        await _rig.NextRoundAsync();

        _rig.PanProbe.Show(45);
        _hung = _rig.TiltProbe.HangRead();
        await _rig.NextRoundAsync();
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)), "in the next pass");

        // One pass has gone by since the read that hangs, which began a whole period after the last good round.
        await _rig.PassAsync(HeadRig.PassesToTheStaleAge - HeadRig.PassesToARound - 1);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)), "at the stale age");
        await _rig.PassAsync(1);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)), "past it");
    }

    /// <summary>
    /// When a probe stops answering while the head holds, by hanging or by throwing, both motors are let go in the
    /// first pass after the last good round has grown too old, and not before. The next aim is refused.
    /// </summary>
    [Test]
    public async Task AProbeThatFallsSilentInAHold_LetsBothMotorsGo_AtTheStaleAge([Values] bool hangs)
    {
        await HoldAsync();
        await _rig.NextRoundAsync();

        if (hangs) _hung = _rig.PanProbe.HangRead();
        else _rig.PanProbe.FailReads();

        // One pass has gone by since that good round began.
        await _rig.PassAsync(HeadRig.PassesToTheStaleAge - 1);
        _rig.AssertBothHold("at the stale age");

        await _rig.PassAsync(1);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
        Assert.That(await _rig.ReasonOfAimAsync(0, 0), Is.EqualTo(PartReason.NoResponse), "the next aim");
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo((2, 2)));
    }

    /// <summary>
    /// A motor that is cool again gets no pulse by itself. The head is well, and only a new aim starts that motor, from
    /// where it was found and not from where it was let go.
    /// </summary>
    [Test]
    public async Task CoolAgain_StartsNoPulse_UntilANewRequest_ThenStartsAtTheMeasuredAngle()
    {
        await HoldAsync();
        _rig.PanProbe.Show(45);
        await _rig.NextRoundAsync();
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)), "too warm");
        _rig.Pan.TurnByHandTo(17);

        await _rig.NextRoundAsync();
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.Overheated), "still at the limit");

        _rig.PanProbe.Show(44.9375);
        await _rig.NextRoundAsync();
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null, "just below it");
        await _rig.PassAsync(HeadRig.PassesToTheBound);
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo((2, 2)));

        _rig.Pan.Mend();
        Assert.That(await _rig.TurnAsync(20, 5), Is.Null, "a new aim");
        Assert.That(HeadRig.Microseconds(_rig.Pan)[2..], Is.EqualTo(new[] { 1689, 1722 }));
    }

    /// <summary>
    /// In a turn a motor too warm, or one whose probe can't be read, is let go and the other held where it was just
    /// read, not at its target, though the head's health already says why. The call ends with that reason once both
    /// stand still, and its note says which of the two it was.
    /// </summary>
    [TestCase(null, PartReason.Overheated, HeadFinding.TurnTooWarm)]
    [TestCase(TemperatureFault.LineDead, PartReason.NoResponse, HeadFinding.TurnWarmthUnknown)]
    [TestCase(TemperatureFault.PowerOnValue, PartReason.BadReadings, HeadFinding.TurnWarmthUnknown)]
    public async Task AMotorsWarmthInATurn_LetsItGo_AndHoldsTheOther(
        TemperatureFault? fault, PartReason reason, HeadFinding finding)
    {
        // The probe is asked before the turn begins, and answers when the test says, so its pass is sure.
        _hung = _rig.PanProbe.HangRead();
        await _rig.NextRoundAsync();
        if (fault is { } given) _rig.PanProbe.Refuse(given);
        else _rig.PanProbe.Show(55);

        var turn = await _rig.BeginATurnAsync();

        // Every second reading of the tilt is off from here, and the one in the pass of the answer is.
        await _rig.PassAsync(1);
        _rig.Tilt.Wander(3);
        await _rig.PassAsync(5);
        await HeadRig.StaysOpenAsync(turn, "before the probe has answered");
        _rig.AssertBothHold("before the probe has answered");

        await _rig.AnswerAsync(_hung);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)));
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(reason));

        await _rig.PassAsync(2);
        _rig.Tilt.Wander(0);
        await _rig.PassAsync(HeadRig.PassesToSettle);
        await HeadRig.StaysOpenAsync(turn, "with the tilt not yet still for long enough");
        await _rig.PassAsync(1);

        Assert.That(await HeadRig.ReasonOfAsync(turn), Is.EqualTo(reason));
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(30, 13)));
        await _rig.PassAsync(3);
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833 }));
        Assert.That(HeadRig.Microseconds(_rig.Tilt), Is.EqualTo(new[] { 1500, 1611, 1644 }));
        Assert.That(_rig.Journal.WaitForTurns(1).Single().Finding, Is.EqualTo(finding));
    }

    /// <summary>Turns the head to pan 10 and tilt 5, where both motors then hold it.</summary>
    private async Task HoldAsync() => Assert.That(await _rig.TurnAsync(10, 5), Is.Null, "the turn to where it holds");

    /// <summary>
    /// Holds that this motor alone was let go, that the other was sent nothing for it, and that the head says why and
    /// refuses an aim.
    /// </summary>
    private async Task AssertOnlyThisOneIsOffAsync(AimAxis off, (int Pan, int Tilt) stops, PartReason reason)
    {
        var writes = (_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count);
        var other = off is AimAxis.Pan ? AimAxis.Tilt : AimAxis.Pan;

        Assert.That(_rig.Driver.State.PulseOf(off), Is.EqualTo(PulseState.Off));
        Assert.That(_rig.Driver.State.PulseOf(other), Is.EqualTo(PulseState.Driving));
        Assert.That(_rig.Stops, Is.EqualTo(stops));
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(reason));
        Assert.That(await _rig.ReasonOfAimAsync(0, 0), Is.EqualTo(reason), "the next aim");

        await _rig.PassAsync(HeadRig.PassesToSettle);
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo(writes));
        Assert.That(_rig.Stops, Is.EqualTo(stops), "told once, not in every pass");
    }
}
