using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors;

/// <summary>
/// The head's driver, over two pretend motors, starts and stops with both motors let go, whatever hangs under it.
/// </summary>
public sealed class HeadDriverTests
{
    private const double RestingPan = 7, RestingTilt = -4;

    private static readonly HeadLimits Limits = HeadLimits.Provisional;

    /// <summary>The most real time a test waits for the loop, far past what it needs.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private FakeTimeProvider _clock = null!;
    private PretendServo _pan = null!;
    private PretendServo _tilt = null!;
    private HeadDriver _head = null!;
    private HungCall? _hung;

    /// <summary>Two motors at rest away from home, and a driver that hasn't started.</summary>
    [SetUp]
    public void FitTheHead()
    {
        _clock = new FakeTimeProvider();
        _pan = new PretendServo(_clock, Limits.PanCalibration, RestingPan);
        _tilt = new PretendServo(_clock, Limits.TiltCalibration, RestingTilt);
        _head = new HeadDriver(_pan, _pan, _tilt, _tilt, Limits, _clock);
        _hung = null;
    }

    /// <summary>Lets go of a call that still hangs, and of the head.</summary>
    [TearDown]
    public async Task LetTheHeadGo()
    {
        _hung?.LetGo();
        await _head.DisposeAsync();
    }

    /// <summary>Nobody knows what a pulse does until the start's stop of that very motor has come back.</summary>
    [Test]
    public async Task EveryPulse_StartsUnknown_UntilAStopOrAWriteReturns()
    {
        Assert.That(Pulses(), Is.EqualTo((PulseState.Unknown, PulseState.Unknown)), "before the start");

        _hung = _tilt.HangWrite();
        var start = _head.QualifyAsync(CancellationToken.None);
        await ReachAsync(_hung);
        Assert.That(Pulses(), Is.EqualTo((PulseState.Off, PulseState.Unknown)), "with the second stop under way");

        _hung.LetGo();
        await ReasonOfAsync(start);
        Assert.That(Pulses(), Is.EqualTo((PulseState.Off, PulseState.Off)), "once both have come back");
    }

    /// <summary>
    /// A start asks both motors to stop, even with nothing running, and sends neither a pulse. Nobody can say yet where
    /// the head stands, so it ends as a lost position, which health and an aim then say too.
    /// </summary>
    [Test]
    public async Task ACleanStart_AsksBothMotorsToStop_AndEndsBothOff()
    {
        var reason = await ReasonOfAsync(_head.QualifyAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(reason, Is.EqualTo(PartReason.PositionLost));
            Assert.That((_pan.Stops, _tilt.Stops), Is.EqualTo((1, 1)));
            Assert.That(Pulses(), Is.EqualTo((PulseState.Off, PulseState.Off)));
            Assert.That(_pan.Writes.Concat(_tilt.Writes), Is.Empty);
        });

        var lost = new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.PositionLost);
        Assert.That(await _head.CheckHealthAsync(CancellationToken.None), Is.EqualTo(new[] { lost }));
    }

    /// <summary>
    /// Pulses that a dead program left on, far from where the head stands, are stopped before anything else is asked of
    /// either motor, so the head doesn't turn to them.
    /// </summary>
    [Test]
    public async Task Restart_WithAChannelLeftEnabledAtAStaleDuty_MovesNothingBeforeARequest()
    {
        _pan.SendPulse(Limits.PanCalibration.PulseAt(35));
        _tilt.SendPulse(Limits.TiltCalibration.PulseAt(-35));

        _hung = _pan.HangRead();
        var start = _head.QualifyAsync(CancellationToken.None);
        await ReachAsync(_hung);
        Assert.That((_pan.Stops, _tilt.Stops), Is.EqualTo((1, 1)), "before the first read");

        _hung.LetGo();
        await ReasonOfAsync(start);
        await PassAsync((int)(Limits.SteadyTime / Limits.LoopPeriod) + 10);

        Assert.Multiple(() =>
        {
            Assert.That((_pan.Degrees, _tilt.Degrees), Is.EqualTo((RestingPan, RestingTilt)));
            Assert.That((_pan.Writes.Count, _tilt.Writes.Count), Is.EqualTo((1, 1)), "no pulse but the old ones");
        });
    }

    /// <summary>
    /// Each pass reads both angles once, one of them unreadable too, so a wire that can't be read never ends the loop.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task EachPass_ReadsBothAngles(bool panCantBeRead)
    {
        if (panCantBeRead) _pan.FailReads();

        await ReasonOfAsync(_head.QualifyAsync(CancellationToken.None));
        Assert.That((_pan.AnsweredReads, _tilt.AnsweredReads), Is.EqualTo((1, 1)), "the start's own pass");

        await PassAsync(3);
        Assert.That((_pan.AnsweredReads, _tilt.AnsweredReads), Is.EqualTo((4, 4)), "three passes later");
    }

    /// <summary>
    /// A start's stop that throws leaves nobody sure of that motor's pulse, and its fault is still held once the head
    /// is found again. The other motor is stopped all the same.
    /// </summary>
    [TestCase(AimAxis.Pan, AimAxis.Tilt)]
    [TestCase(AimAxis.Tilt, AimAxis.Pan)]
    public async Task AFailedDisable_IsRecordedAsAStopNotMade(AimAxis failing, AimAxis other)
    {
        (failing is AimAxis.Pan ? _pan : _tilt).FailWrites();

        var reason = await ReasonOfAsync(_head.QualifyAsync(CancellationToken.None));

        Assert.That(reason, Is.EqualTo(PartReason.PositionLost));
        Assert.That((_pan.Stops, _tilt.Stops), Is.EqualTo((1, 1)));
        Assert.That(_head.State.PulseOf(failing), Is.EqualTo(PulseState.Unknown));
        Assert.That(_head.State.PulseOf(other), Is.EqualTo(PulseState.Off));

        _head.State.Settle(AimAngles.Home);
        Assert.That(_head.State.CheckPosition().Reason, Is.EqualTo(PartReason.HardwareFault));
    }

    /// <summary>
    /// A stop asks both motors to stop once more, though both are off already, and sends no pulse. A second stop does
    /// nothing more.
    /// </summary>
    [Test]
    public async Task TheHeadsStop_DisablesBothThroughTheLoop_AndEndsWithinItsBound()
    {
        await ReasonOfAsync(_head.QualifyAsync(CancellationToken.None));
        var (pan, tilt) = (_pan.Stops, _tilt.Stops);

        await StopWithinItsBoundAsync();
        await StopWithinItsBoundAsync();

        Assert.Multiple(() =>
        {
            Assert.That((_pan.Stops, _tilt.Stops), Is.EqualTo((pan + 1, tilt + 1)));
            Assert.That(Pulses(), Is.EqualTo((PulseState.Off, PulseState.Off)));
            Assert.That(_pan.Writes.Concat(_tilt.Writes), Is.Empty);
        });
    }

    /// <summary>A read of an angle that never answers holds up neither the stop nor the start it was part of.</summary>
    [Test]
    public async Task TheHeadsStop_EndsWithinItsBound_WithAnAngleReadHung()
    {
        _hung = _pan.HangRead();
        var start = _head.QualifyAsync(CancellationToken.None);
        await ReachAsync(_hung);

        await StopWithinItsBoundAsync();

        Assert.That((_pan.Stops, _tilt.Stops), Is.EqualTo((2, 2)));
        Assert.That(await ReasonOfAsync(start), Is.EqualTo(PartReason.ProtectionLockout));
    }

    /// <summary>
    /// A motor's stop that hangs holds the loop, never whoever stops the head: the stop walks away when its token ends,
    /// and letting the head go comes back too.
    /// </summary>
    [Test]
    public async Task TheHeadsStop_EndsWithItsToken_WithAPulseWriteHung()
    {
        await ReasonOfAsync(_head.QualifyAsync(CancellationToken.None));
        _hung = _tilt.HangWrite();
        using var givingUp = new CancellationTokenSource();

        var stop = Task.Run(() => _head.StopAsync(givingUp.Token));
        await ReachAsync(_hung);
        bool endedEarly = stop.IsCompleted;
        await givingUp.CancelAsync();

        Assert.That(endedEarly, Is.False);
        Assert.That(() => stop.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(() => Task.Run(() => _head.DisposeAsync().AsTask()).WaitAsync(Patience), Throws.Nothing);
    }

    /// <summary>
    /// A motor's stop that is slow, but comes back before the token ends, lets the head's stop end well.
    /// </summary>
    [Test]
    public async Task TheHeadsStop_WaitsForASlowStop_ThatComesBackInTime()
    {
        await ReasonOfAsync(_head.QualifyAsync(CancellationToken.None));
        _hung = _tilt.HangWrite();

        var stop = Task.Run(() => _head.StopAsync(CancellationToken.None));
        await ReachAsync(_hung);
        _hung.LetGo();

        Assert.That(() => stop.WaitAsync(Patience), Throws.Nothing);
        Assert.That(Pulses(), Is.EqualTo((PulseState.Off, PulseState.Off)));
    }

    /// <summary>
    /// A stopped head refuses an aim for being stopped, and one that runs refuses the same aim for not knowing where it
    /// stands. Neither sends a pulse.
    /// </summary>
    [Test]
    public async Task AnAimAfterTheStop_IsRefused()
    {
        var aim = new AimAngles(10, 0);
        await ReasonOfAsync(_head.QualifyAsync(CancellationToken.None));
        Assert.That(await ReasonOfAsync(_head.AimAtAsync(aim, CancellationToken.None)),
            Is.EqualTo(PartReason.PositionLost), "before the stop");

        await StopWithinItsBoundAsync();

        Assert.That(await ReasonOfAsync(_head.AimAtAsync(aim, CancellationToken.None)),
            Is.EqualTo(PartReason.ProtectionLockout), "after it");
        Assert.That(_pan.Writes.Concat(_tilt.Writes), Is.Empty);
    }

    /// <summary>A head stopped before it ever started doesn't start, and says it is stopped.</summary>
    [Test]
    public async Task AStartAfterTheStop_StartsNothing()
    {
        await StopWithinItsBoundAsync();

        var reason = await ReasonOfAsync(_head.QualifyAsync(CancellationToken.None));

        Assert.That(reason, Is.EqualTo(PartReason.ProtectionLockout));
        Assert.That((_pan.Stops, _pan.AnsweredReads), Is.EqualTo((0, 0)));
    }

    /// <summary>
    /// A caller that has already given up gets its own cancellation, from an aim and from a health check.
    /// </summary>
    [Test]
    public void ACallAlreadyGivenUpOn_IsCancelled()
    {
        var givenUp = new CancellationToken(canceled: true);

        Assert.That(() => _head.AimAtAsync(AimAngles.Home, givenUp), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(() => _head.CheckHealthAsync(givenUp), Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>What both motors' pulses do, as the driver holds it.</summary>
    private (PulseState Pan, PulseState Tilt) Pulses() =>
        (_head.State.PulseOf(AimAxis.Pan), _head.State.PulseOf(AimAxis.Tilt));

    /// <summary>Lets this many passes go by, each one read to its end.</summary>
    private async Task PassAsync(int passes)
    {
        for (int pass = 0; pass < passes; pass++)
        {
            int answered = _tilt.AnsweredReads;
            _clock.Advance(Limits.LoopPeriod);

            // The tilt is read last, so its answer says both were read.
            long since = TimeProvider.System.GetTimestamp();
            while (_tilt.AnsweredReads == answered && TimeProvider.System.GetElapsedTime(since) < Patience)
                await Task.Delay(1);
            Assert.That(_tilt.AnsweredReads, Is.GreaterThan(answered), "The loop made no pass.");
        }
    }

    /// <summary>Stops the head, which must end before its token does.</summary>
    private async Task StopWithinItsBoundAsync()
    {
        using var bound = new CancellationTokenSource(Patience);
        await _head.StopAsync(bound.Token);
        Assert.That(bound.IsCancellationRequested, Is.False);
    }

    /// <summary>Waits until the call that hangs is in.</summary>
    private static async Task ReachAsync(HungCall hung)
    {
        await Task.WhenAny(hung.Reached, Task.Delay(Patience));
        Assert.That(hung.Reached.IsCompleted, Is.True, "The call that hangs was never made.");
    }

    /// <summary>Why the head failed this call, or none when it ended well.</summary>
    private static async Task<PartReason?> ReasonOfAsync(Task call)
    {
        try
        {
            await call.WaitAsync(Patience);
            return null;
        }
        catch (PartFailedException failed) when (failed.Part is DevicePart.HeadPosition)
        {
            return failed.Reason;
        }
    }
}
