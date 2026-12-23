using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors;

/// <summary>
/// The head's driver, over two pretend motors, starts and stops with both motors let go, whatever hangs or fails under
/// it.
/// </summary>
public sealed class HeadDriverTests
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

    /// <summary>Nobody knows what a pulse does until the start's stop of that very motor has come back.</summary>
    [Test]
    public async Task EveryPulse_StartsUnknown_UntilAStopOrAWriteReturns()
    {
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Unknown, PulseState.Unknown)), "before the start");

        _hung = _rig.Tilt.HangWrite();
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await ReachAsync(_hung);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Unknown)), "with the second stop under way");

        _hung.LetGo();
        await _rig.FinishAsync(start);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)), "once both have come back");
    }

    /// <summary>
    /// A start asks both motors to stop once, even with nothing running, and sends neither a pulse. It ends well, and
    /// health says so.
    /// </summary>
    [Test]
    public async Task ACleanStart_AsksBothMotorsToStop_AndEndsBothOff()
    {
        var reason = await _rig.StartAsync();

        Assert.Multiple(() =>
        {
            Assert.That(reason, Is.Null);
            Assert.That(_rig.Stops, Is.EqualTo((1, 1)));
            Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
            Assert.That(_rig.Writes, Is.Empty);
        });

        await _rig.AssertHeadAndSupplyAsync(null, "once started");
    }

    /// <summary>
    /// Pulses that a dead program left on, far from where the head stands, are stopped before anything else is asked of
    /// either motor, so the head doesn't turn to them.
    /// </summary>
    [Test]
    public async Task Restart_WithAChannelLeftEnabledAtAStaleDuty_MovesNothingBeforeARequest()
    {
        _rig.Pan.SendPulse(Limits.PanCalibration.PulseAt(35));
        _rig.Tilt.SendPulse(Limits.TiltCalibration.PulseAt(-35));

        _hung = _rig.Pan.HangRead();
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await ReachAsync(_hung);
        Assert.That(_rig.Stops, Is.EqualTo((1, 1)), "before the first read");

        _hung.LetGo();
        await _rig.FinishAsync(start);
        await _rig.PassAsync(10);

        Assert.Multiple(() =>
        {
            Assert.That((_rig.Pan.Degrees, _rig.Tilt.Degrees), Is.EqualTo((7.0, -4.0)));
            Assert.That((_rig.Pan.Writes.Count, _rig.Tilt.Writes.Count), Is.EqualTo((1, 1)), "only the old pulses");
        });
    }

    /// <summary>
    /// Each pass reads both angles once, one of them unreadable too, so a wire that can't be read never ends the loop.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task EachPass_ReadsBothAngles(bool panCantBeRead)
    {
        if (panCantBeRead) _rig.Pan.FailReads();

        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.FirstPassAsync();
        Assert.That((_rig.Pan.AnsweredReads, _rig.Tilt.AnsweredReads), Is.EqualTo((1, 1)), "the start's own pass");

        await _rig.PassAsync(3);
        Assert.That((_rig.Pan.AnsweredReads, _rig.Tilt.AnsweredReads), Is.EqualTo((4, 4)), "three passes later");
        await _rig.FinishAsync(start);
    }

    /// <summary>
    /// A start's stop that throws leaves nobody sure of that motor's pulse, which fails the start and stays held. Both
    /// motors are asked again in every pass, and the other one is off all the same.
    /// </summary>
    [TestCase(AimAxis.Pan, AimAxis.Tilt)]
    [TestCase(AimAxis.Tilt, AimAxis.Pan)]
    public async Task AFailedDisable_IsRecordedAsAStopNotMade(AimAxis failing, AimAxis other)
    {
        _rig.MotorOf(failing).FailWrites();

        Assert.That(await _rig.StartAsync(), Is.EqualTo(PartReason.HardwareFault));
        Assert.That(_rig.MotorOf(failing).Stops, Is.GreaterThan(1));
        Assert.That(_rig.MotorOf(other).Stops, Is.AtLeast(1));
        Assert.That(_rig.Driver.State.PulseOf(failing), Is.EqualTo(PulseState.Unknown));
        Assert.That(_rig.Driver.State.PulseOf(other), Is.EqualTo(PulseState.Off));

        await TheFaultStaysHeldAsync(failing);
    }

    /// <summary>
    /// The stop of a motor whose position was lost can throw too. Nobody is sure of that pulse then, and its fault is
    /// said before the lost position and outlasts it.
    /// </summary>
    [TestCase(AimAxis.Pan, AimAxis.Tilt)]
    [TestCase(AimAxis.Tilt, AimAxis.Pan)]
    public async Task AFailedDisable_OfAHeadThatWasLost_IsRecordedToo(AimAxis failing, AimAxis other)
    {
        await _rig.StartAsync();
        _rig.MotorOf(failing).FailWrites();
        _rig.MotorOf(failing).FailReads();

        await _rig.PassAsync(2);

        _rig.WaitForReason(PartReason.HardwareFault);
        Assert.That(() => _rig.Driver.State.PulseOf(failing), Is.EqualTo(PulseState.Unknown).After(1000, 1));
        Assert.That(_rig.Driver.State.PulseOf(other), Is.EqualTo(PulseState.Off));

        await TheFaultStaysHeldAsync(failing);
    }

    /// <summary>
    /// A stop asks both motors to stop once more, though both are off already, and sends no pulse. A second stop does
    /// nothing more.
    /// </summary>
    [Test]
    public async Task TheHeadsStop_DisablesBothThroughTheLoop_AndEndsWithinItsBound()
    {
        await _rig.StartAsync();
        var (pan, tilt) = _rig.Stops;

        await StopWithinItsBoundAsync();
        await StopWithinItsBoundAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_rig.Stops, Is.EqualTo((pan + 1, tilt + 1)));
            Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
            Assert.That(_rig.Writes, Is.Empty);
        });
    }

    /// <summary>
    /// A head that holds its last aim is let go when it stops: neither motor has a pulse any more, and neither turns.
    /// </summary>
    [Test]
    public async Task TheHeadsStop_DisablesBothThroughTheLoop_OfAHeadThatHolds()
    {
        await _rig.StartAsync();
        Assert.That(await _rig.TurnAsync(30, 10), Is.Null);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Driving, PulseState.Driving)));
        var stood = (_rig.Pan.Degrees, _rig.Tilt.Degrees);

        await StopWithinItsBoundAsync();
        _rig.Clock.Advance(Limits.LoopPeriod * 10);

        Assert.Multiple(() =>
        {
            Assert.That((_rig.Pan.Pulse, _rig.Tilt.Pulse), Is.EqualTo(((PulseWidth?)null, (PulseWidth?)null)));
            Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
            Assert.That((_rig.Pan.Degrees, _rig.Tilt.Degrees), Is.EqualTo(stood));
        });
    }

    /// <summary>
    /// A motor that can't be stopped as the head stops fails that stop, so whoever stops the head hears of it. Both
    /// motors were still told, once each, and a second stop says the same and tells neither.
    /// </summary>
    [TestCase(AimAxis.Pan, AimAxis.Tilt)]
    [TestCase(AimAxis.Tilt, AimAxis.Pan)]
    public async Task AMotorThatCantBeStopped_FailsTheHeadsStop(AimAxis failing, AimAxis other)
    {
        await _rig.StartAsync();
        var (pan, tilt) = _rig.Stops;
        _rig.MotorOf(failing).FailWrites();

        Assert.That(await HeadRig.ReasonOfAsync(StopWithinItsBoundAsync()), Is.EqualTo(PartReason.HardwareFault));
        Assert.That(await HeadRig.ReasonOfAsync(StopWithinItsBoundAsync()), Is.EqualTo(PartReason.HardwareFault),
            "the second stop");

        Assert.Multiple(() =>
        {
            Assert.That(_rig.Stops, Is.EqualTo((pan + 1, tilt + 1)));
            Assert.That(_rig.Driver.State.PulseOf(failing), Is.EqualTo(PulseState.Unknown));
            Assert.That(_rig.Driver.State.PulseOf(other), Is.EqualTo(PulseState.Off));
            Assert.That(async () => await _rig.Driver.DisposeAsync(), Throws.Nothing);
        });
    }

    /// <summary>
    /// A motor that couldn't be stopped at the start, and can be at the end, ends off, so the head's stop ends well.
    /// </summary>
    [Test]
    public async Task AMotorThatCanBeStoppedAgain_LetsTheHeadsStopEndWell()
    {
        _rig.Pan.FailWrites();
        await _rig.StartAsync();
        _rig.Pan.Mend();

        await StopWithinItsBoundAsync();

        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
    }

    /// <summary>A read of an angle that never answers holds up neither the stop nor the start it was part of.</summary>
    [Test]
    public async Task TheHeadsStop_EndsWithinItsBound_WithAnAngleReadHung()
    {
        _hung = _rig.Pan.HangRead();
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await ReachAsync(_hung);

        await StopWithinItsBoundAsync();

        Assert.That(_rig.Stops, Is.EqualTo((2, 2)));
        Assert.That(await HeadRig.ReasonOfAsync(start), Is.EqualTo(PartReason.ProtectionLockout));
    }

    /// <summary>
    /// A motor's stop that hangs holds the loop, never whoever stops the head: the stop walks away when its token ends,
    /// and letting the head go comes back too.
    /// </summary>
    [Test]
    public async Task TheHeadsStop_EndsWithItsToken_WithAPulseWriteHung()
    {
        await _rig.StartAsync();
        _hung = _rig.Tilt.HangWrite();
        using var givingUp = new CancellationTokenSource();

        var stop = Task.Run(() => _rig.Driver.StopAsync(givingUp.Token));
        await ReachAsync(_hung);
        bool endedEarly = stop.IsCompleted;
        await givingUp.CancelAsync();

        Assert.That(endedEarly, Is.False);
        Assert.That(() => stop.WaitAsync(HeadRig.Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(() => Task.Run(() => _rig.Driver.DisposeAsync().AsTask()).WaitAsync(HeadRig.Patience),
            Throws.Nothing);
    }

    /// <summary>
    /// A motor's stop that is slow, but comes back before the token ends, lets the head's stop end well.
    /// </summary>
    [Test]
    public async Task TheHeadsStop_WaitsForASlowStop_ThatComesBackInTime()
    {
        await _rig.StartAsync();
        _hung = _rig.Tilt.HangWrite();

        var stop = Task.Run(() => _rig.Driver.StopAsync(CancellationToken.None));
        await ReachAsync(_hung);
        _hung.LetGo();

        Assert.That(() => stop.WaitAsync(HeadRig.Patience), Throws.Nothing);
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
    }

    /// <summary>
    /// A stopped head refuses an aim that would have landed before, and sends no pulse for it.
    /// </summary>
    [Test]
    public async Task AnAimAfterTheStop_IsRefused()
    {
        await _rig.StartAsync();
        Assert.That(await _rig.TurnAsync(10, 0), Is.Null, "before the stop");
        int writes = _rig.Writes.Count();

        await StopWithinItsBoundAsync();

        Assert.That(await _rig.ReasonOfAimAsync(20, 0), Is.EqualTo(PartReason.ProtectionLockout), "after it");
        Assert.That(_rig.Writes.Count(), Is.EqualTo(writes));
    }

    /// <summary>
    /// A head stopped before it ever started stops well, then doesn't start, and says it is stopped.
    /// </summary>
    [Test]
    public async Task AStartAfterTheStop_StartsNothing()
    {
        await StopWithinItsBoundAsync();

        var reason = await HeadRig.ReasonOfAsync(_rig.Driver.QualifyAsync(CancellationToken.None));

        Assert.That(reason, Is.EqualTo(PartReason.ProtectionLockout));
        Assert.That((_rig.Pan.Stops, _rig.Pan.AnsweredReads), Is.EqualTo((0, 0)));
    }

    /// <summary>
    /// A loop that breaks before it has told a motor anything still ends the start it was part of, and both motors are
    /// told to stop as it goes.
    /// </summary>
    [Test]
    public async Task ALoopThatBreaks_EndsItsStart_WithBothMotorsStopped()
    {
        await using var head = _rig.DriverOn(new TimelessClock());

        var reason = await HeadRig.ReasonOfAsync(head.QualifyAsync(CancellationToken.None));

        Assert.That(reason, Is.EqualTo(PartReason.PositionLost));
        Assert.That(_rig.Stops, Is.EqualTo((1, 1)));
    }

    /// <summary>
    /// A caller that has already given up gets its own cancellation, from an aim and from a health check.
    /// </summary>
    [Test]
    public void ACallAlreadyGivenUpOn_IsCancelled()
    {
        var givenUp = new CancellationToken(canceled: true);

        Assert.That(() => _rig.Driver.AimAtAsync(AimAngles.Home, givenUp),
            Throws.InstanceOf<OperationCanceledException>());
        Assert.That(() => _rig.Driver.CheckHealthAsync(givenUp), Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>
    /// Mends the motor whose stop threw: its fault is still said once the head is steady, and to an aim past the reach
    /// too. Only a new driver comes up.
    /// </summary>
    private async Task TheFaultStaysHeldAsync(AimAxis failing)
    {
        // The stop that works again lets the first edge be made, so a start's whole check of the switch comes first.
        _rig.MotorOf(failing).Mend();
        await _rig.PassAsync(HeadRig.PassesUntilReadingsCount + HeadRig.PassesToSettle + 2);
        _rig.WaitForReason(PartReason.HardwareFault);

        await _rig.PassAsync(10);
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.HardwareFault));
        Assert.That(await _rig.ReasonOfAimAsync(36, 0), Is.EqualTo(PartReason.HardwareFault), "past the reach");

        await StopWithinItsBoundAsync();
        await using var next = _rig.DriverOn(_rig.Clock);
        Assert.That(await _rig.FinishAsync(next.QualifyAsync(CancellationToken.None)), Is.Null, "a new driver");
    }

    /// <summary>Stops the head, which must end before its token does.</summary>
    private async Task StopWithinItsBoundAsync()
    {
        using var bound = new CancellationTokenSource(HeadRig.Patience);
        await _rig.Driver.StopAsync(bound.Token);
        Assert.That(bound.IsCancellationRequested, Is.False);
    }

    /// <summary>Waits until the call that hangs is in.</summary>
    private static async Task ReachAsync(HungCall hung)
    {
        await Task.WhenAny(hung.Reached, Task.Delay(HeadRig.Patience));
        Assert.That(hung.Reached.IsCompleted, Is.True, "The call that hangs was never made.");
    }

    /// <summary>A clock that can never tell the time, which no part of the head expects.</summary>
    private sealed class TimelessClock : FakeTimeProvider
    {
        /// <inheritdoc />
        public override long GetTimestamp() => throw new InvalidOperationException();
    }
}
