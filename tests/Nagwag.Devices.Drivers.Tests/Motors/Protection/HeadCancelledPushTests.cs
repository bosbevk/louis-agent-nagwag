using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Tests.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Motors.Protection;

/// <summary>
/// A caller who gives up doesn't wipe out how long a stuck motor has pushed. Only a motor that moves begins again, so a
/// healthy one never stalls, however often its caller changes its mind.
/// </summary>
public sealed class HeadCancelledPushTests
{
    private const string GivenUp = "given up on";

    private HeadRig _rig = null!;

    /// <summary>A head at rest, facing home, with a driver that hasn't started.</summary>
    [SetUp]
    public void FitTheHead() => _rig = new HeadRig(AimAngles.Home);

    /// <summary>Lets go of the head.</summary>
    [TearDown]
    public async Task LetTheHeadGo() => await _rig.DisposeAsync();

    /// <summary>
    /// An aim given up on just before its stuck motor would stall is a stall all the same: that motor is let go instead
    /// of held, and the other one is held. Three of them lock the head out.
    /// </summary>
    [Test]
    public async Task ACancelJustBeforeAStall_IsCountedAsOne()
    {
        await _rig.StartAsync();
        _rig.Pan.Freeze();

        for (int aim = 1; aim <= 3; aim++)
        {
            Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null, $"before aim {aim}");

            // The first pass after the pulses begins the time, so the cancel is found in the last one before it is up.
            string end = await GiveUpAfterAsync(HeadRig.PassesToAStall - 1, 30, 10, stopsBefore: (aim, 1));

            Assert.That(end, Is.EqualTo(nameof(PartReason.OverCurrent)), $"aim {aim}");
            Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)), $"after aim {aim}");
        }

        Assert.That(await _rig.ReasonOfAimAsync(30, 10), Is.EqualTo(PartReason.ProtectionLockout), "the fourth");
        Assert.That(HeadRig.Microseconds(_rig.Pan), Is.EqualTo(new[] { 1500, 1833, 1500, 1833, 1500, 1833 }));
    }

    /// <summary>
    /// Short pushes from the same place add up, though a hold comes after each. The first three aims end as their
    /// callers' cancellations, and in the fourth the motor has pushed for long enough to be let go.
    /// </summary>
    [TestCase(AimAxis.Pan, 1833)]
    [TestCase(AimAxis.Tilt, 1611)]
    public async Task ShortPushesFromOnePlace_AddUp(AimAxis stuck, int target)
    {
        await _rig.StartAsync();
        _rig.MotorOf(stuck).Freeze();

        for (int aim = 1; aim <= 3; aim++)
            Assert.That(await GiveUpAfterAsync(1, 30, 10), Is.EqualTo(GivenUp), $"aim {aim}");
        Assert.That(_rig.Stops, Is.EqualTo((1, 1)), "after three");

        Assert.That(await GiveUpAfterAsync(1, 30, 10), Is.EqualTo(nameof(PartReason.OverCurrent)), "the fourth");
        Assert.That(_rig.Driver.State.PulseOf(stuck), Is.EqualTo(PulseState.Off));
        Assert.That(HeadRig.Microseconds(_rig.MotorOf(stuck)),
            Is.EqualTo(new[] { 1500, target, 1500, target, 1500, target, 1500, target }));
    }

    /// <summary>
    /// A motor held because the other one stalled keeps the time it has pushed itself. So when it is still stuck in the
    /// next turn it is let go after what was left of its time, and not after a whole one.
    /// </summary>
    [Test]
    public async Task AMotorHeldForTheOthersStall_KeepsItsTime()
    {
        await _rig.StartAsync();
        _rig.Pan.Freeze();
        for (int aim = 1; aim <= 2; aim++)
            Assert.That(await GiveUpAfterAsync(1, 30, 0), Is.EqualTo(GivenUp), $"aim {aim}");

        // The pan has pushed for 0.1 s by now and the tilt for none, so the pan stalls first.
        _rig.Tilt.Freeze();
        var turn = _rig.AimAsync(30, 10);
        await _rig.PassUntilSentAsync((_rig.Pan.Writes.Count + 1, _rig.Tilt.Writes.Count + 1));
        await _rig.PassAsync(8);
        _rig.AssertBothHold("a pass before the pan stalls");
        await _rig.PassAsync(1);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Driving)));
        Assert.That(HeadRig.Microseconds(_rig.Tilt)[^1], Is.EqualTo(1500), "where the tilt is held");
        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.OverCurrent));

        _rig.Pan.Mend();
        var next = _rig.AimAsync(30, 10);
        await _rig.PassUntilSentAsync((_rig.Pan.Writes.Count + 2, _rig.Tilt.Writes.Count + 1));
        await _rig.PassAsync(2);
        Assert.That(_rig.Driver.State.PulseOf(AimAxis.Tilt), Is.EqualTo(PulseState.Driving), "a pass early");
        await _rig.PassAsync(1);
        Assert.That(_rig.Driver.State.PulseOf(AimAxis.Tilt), Is.EqualTo(PulseState.Off));
        Assert.That(await _rig.FinishTurnAsync(next), Is.EqualTo(PartReason.OverCurrent));
    }

    /// <summary>
    /// A motor that jams on one side is counted each time its turn is given up on after 0.2 seconds there, though the
    /// head turns away freely in between.
    /// </summary>
    [Test]
    public async Task AJamOnOneSide_LocksTheHeadOut_ThoughItTurnsAwayInBetween()
    {
        await _rig.StartAsync();

        for (int round = 1; round <= 3; round++)
        {
            Assert.That(await _rig.TurnAsync(-30, -10), Is.Null, $"the turn away before round {round}");

            // Jammed only once it is on its way, since it would else press there before its pulse. Two passes bring it
            // to the jam, and the one that finds the cancel is the fourth after those.
            string end = await GiveUpAfterAsync(5, 30, 10, onceSent: () => _rig.Pan.JamAt(10));
            Assert.That(end, Is.EqualTo(nameof(PartReason.OverCurrent)), $"round {round}");
            _rig.Pan.Mend();
        }

        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.ProtectionLockout));
    }

    /// <summary>
    /// A caller may change its mind as often as it likes: twenty aims, there and back, each given up on in the first
    /// pass that reads the head moving, let go of no motor, and the next aim lands.
    /// </summary>
    [Test]
    public async Task ACallerWhoOftenChangesItsMind_NeverStallsAHealthyHead()
    {
        await _rig.StartAsync();

        for (int aim = 1; aim <= 20; aim++)
        {
            int way = WayOf(aim);
            Assert.That(await GiveUpAfterAsync(0, 30 * way, 10 * way), Is.EqualTo(GivenUp), $"aim {aim}");
        }

        _rig.AssertBothHold("after twenty");
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null);
        Assert.That(await _rig.TurnAsync(12, -8), Is.Null, "the next aim");
    }

    /// <summary>
    /// Motors that start late are no jam either. Three aims given up on before they move add up, and the fourth, which
    /// lands, clears that, however often it all happens.
    /// </summary>
    [Test]
    public async Task ACallerWhoChangesItsMindBeforeALateMotorMoves_NeverStallsIt()
    {
        await _rig.StartAsync();
        foreach (var servo in new[] { _rig.Pan, _rig.Tilt }) servo.StartLateBy(TimeSpan.FromMilliseconds(100));

        for (int time = 1; time <= 3; time++)
        {
            int way = WayOf(time);
            for (int aim = 1; aim <= 3; aim++)
                Assert.That(await GiveUpAfterAsync(1, 30 * way, 10 * way), Is.EqualTo(GivenUp), $"{time}, aim {aim}");

            Assert.That(await _rig.TurnAsync(30 * way, 10 * way), Is.Null, $"{time}, the one that lands");
        }

        _rig.AssertBothHold("after three times");
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null);
    }

    /// <summary>
    /// A turn whose time is up looks at the push the same way: a motor that has pushed for 0.2 seconds by then is let
    /// go as stalled, and one that has for a pass less is held.
    /// </summary>
    [TestCase(5, PartReason.OverCurrent, false)]
    [TestCase(4, PartReason.NoResponse, true)]
    public async Task APushAsTheTurnsTimeIsUp_IsLookedAtToo(int passesOff, PartReason reason, bool isHeld)
    {
        var pan = isHeld ? PulseState.Driving : PulseState.Off;
        await _rig.StartAsync();
        var turn = await _rig.BeginATurnAsync();

        // The pan is there soon, and the tilt never stands still, so the turn stays open until its time is up.
        _rig.Tilt.Wander(2);
        await _rig.PassAsync(HeadRig.PassesToTheMoveBound - passesOff);
        _rig.Pan.TurnByHandTo(10);
        await _rig.PassAsync(passesOff);
        _rig.Tilt.Mend();

        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(reason));
        Assert.That(_rig.Pulses, Is.EqualTo((pan, PulseState.Driving)));
    }

    /// <summary>
    /// A push whose cancel comes with an angle that can't be read isn't judged, since the last reading is an old one.
    /// The position is lost first, both motors are let go for that, and no stall is counted.
    /// </summary>
    [TestCase(AimAxis.Pan)]
    [TestCase(AimAxis.Tilt)]
    public async Task ACancelledPush_ThatCantBeRead_IsntCounted(AimAxis unread)
    {
        await using var rig = new HeadRig(AimAngles.Home, HeadSamples.Limits(stallsToLockout: 1));
        using var givingUp = new CancellationTokenSource();
        await rig.StartAsync();
        rig.Pan.Freeze();
        var turn = await rig.BeginATurnAsync(givingUp.Token);
        await rig.PassAsync(HeadRig.PassesToAStall - 1);

        rig.MotorOf(unread).FailReads();
        await givingUp.CancelAsync();
        Assert.That(await rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.PositionLost));
        Assert.That(rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));

        rig.MotorOf(unread).Mend();
        await rig.PassAsync(HeadRig.PassesToSettle + 3);
        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.Null);
    }

    /// <summary>
    /// On a head marked as stopped the stuck motor is let go too, and the other one isn't held for it: neither is sent
    /// a pulse, and the call says the stop.
    /// </summary>
    [Test]
    public async Task ACancelledPush_OfAHeadThatIsStopped_HoldsNeitherMotor()
    {
        using var givingUp = new CancellationTokenSource();
        await _rig.StartAsync();
        _rig.Pan.Freeze();
        var turn = await _rig.BeginATurnAsync(givingUp.Token);
        await _rig.PassAsync(HeadRig.PassesToAStall - 1);

        _rig.Driver.State.MarkStopped();
        await givingUp.CancelAsync();
        await _rig.PassAsync(1);

        Assert.That(_rig.Driver.State.PulseOf(AimAxis.Pan), Is.EqualTo(PulseState.Off));
        Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo((2, 2)));
        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.ProtectionLockout));
    }

    /// <summary>Which way this one of several aims goes: there first, then back.</summary>
    private static int WayOf(int aim) => aim % 2 == 0 ? -1 : 1;

    /// <summary>
    /// Asks for this aim, gives up on it once this many passes have gone by after its pulses, so the pass after them
    /// finds that, and says how it ended.
    /// </summary>
    private async Task<string> GiveUpAfterAsync(int passes, int panDegrees, int tiltDegrees, Action? onceSent = null,
        (int Pan, int Tilt)? stopsBefore = null)
    {
        // A motor with no pulse is first given the one for where it stands.
        var (pan, tilt) = _rig.Pulses;
        var writes = (_rig.Pan.Writes.Count + (pan is PulseState.Driving ? 1 : 2),
            _rig.Tilt.Writes.Count + (tilt is PulseState.Driving ? 1 : 2));

        using var givingUp = new CancellationTokenSource();
        var turn = _rig.AimAsync(panDegrees, tiltDegrees, givingUp.Token);
        await _rig.PassUntilSentAsync(writes);
        onceSent?.Invoke();
        await _rig.PassAsync(passes);
        if (stopsBefore is { } stops) Assert.That(_rig.Stops, Is.EqualTo(stops), "before it is given up on");
        await givingUp.CancelAsync();

        try
        {
            return $"{await _rig.FinishTurnAsync(turn)}";
        }
        catch (OperationCanceledException)
        {
            return GivenUp;
        }
    }
}
