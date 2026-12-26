using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Drivers.Tests.Motors.Hardware;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors.Temperature;

/// <summary>
/// No motor is given a pulse before both are known to be cool, however the head's start goes, and a probe that hangs is
/// heard of when the head stops.
/// </summary>
public sealed class HeadWarmStartTests
{
    private HeadRig _rig = null!;
    private HungCall? _hung;

    /// <summary>A head at rest at home, with a driver that hasn't started.</summary>
    [SetUp]
    public void FitTheHead()
    {
        _rig = new HeadRig(AimAngles.Home);
        _hung = null;
    }

    /// <summary>Lets go of a read that still hangs, and of the head.</summary>
    [TearDown]
    public async Task LetTheHeadGo()
    {
        _hung?.LetGo();
        await _rig.DisposeAsync();
    }

    /// <summary>
    /// A head that has long been steady isn't ready while a probe hasn't answered, whether or not the other has: the
    /// start isn't done, an aim fails and no pulse goes out. Once both have, it comes up and turns.
    /// </summary>
    [TestCase(AimAxis.Pan, 0)]
    [TestCase(AimAxis.Tilt, 1)]
    public async Task NoPulseStarts_BeforeTheFirstCoolSample(AimAxis silent, int answeredByPan)
    {
        _hung = _rig.ProbeOf(silent).HangRead();
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.PassUntilReadingsCountAsync();

        // A second after its start the head is steady, and the read is still in time.
        await _rig.PassAsync(HeadRig.PassesToSettle * 2);

        Assert.That((_rig.PanProbe.AnsweredReads, _rig.TiltProbe.AnsweredReads), Is.EqualTo((answeredByPan, 0)));
        await HeadRig.StaysOpenAsync(start, "with a probe silent");
        Assert.That(await _rig.ReasonOfAimAsync(30, 10), Is.EqualTo(PartReason.NoResponse));
        Assert.That(_rig.Writes, Is.Empty);

        await _rig.AnswerAsync(_hung);
        Assert.That(await HeadRig.ReasonOfAsync(start), Is.Null, "once both have answered");
        Assert.That(await _rig.TurnAsync(30, 10), Is.Null);
    }

    /// <summary>
    /// A start that finds a motor too warm ends at once, and no pulse goes out. The driver goes on, so once that motor
    /// is cool the head may turn, but only for a new aim.
    /// </summary>
    [TestCase(AimAxis.Pan)]
    [TestCase(AimAxis.Tilt)]
    public async Task ARestartWhileTooWarm_StartsNoPulse(AimAxis warm)
    {
        _rig.ProbeOf(warm).Show(55);
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.FirstPassAsync();
        await _rig.PassAsync(1);

        // The clock stands still from here, so a start that waited for anything more would never end.
        Assert.That(await HeadRig.ReasonOfAsync(start), Is.EqualTo(PartReason.Overheated));
        Assert.That(await _rig.ReasonOfAimAsync(30, 10), Is.EqualTo(PartReason.Overheated), "an aim");

        // The start ended before the switch was checked, and that check has passed well before the next round.
        _rig.ProbeOf(warm).Show(44.9375);
        await _rig.NextRoundAsync();
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null, "once it is cool");
        Assert.That(_rig.Writes, Is.Empty);

        Assert.That(await _rig.TurnAsync(30, 10), Is.Null, "a new aim");
    }

    /// <summary>
    /// A probe that never answers holds up the start until the stale age is over, and no longer, though its caller
    /// would wait.
    /// </summary>
    [Test]
    public async Task AProbeSilentFromTheStart_EndsTheStartAtTheStaleAge()
    {
        _hung = _rig.PanProbe.HangRead();
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.FirstPassAsync();

        await _rig.PassAsync(HeadRig.PassesToTheStaleAge - 1);
        await HeadRig.StaysOpenAsync(start, "just before the stale age");

        await _rig.PassAsync(1);
        Assert.That(await HeadRig.ReasonOfAsync(start), Is.EqualTo(PartReason.NoResponse));
    }

    /// <summary>
    /// A probe that gives no true temperature at first, as one just powered on does, is asked again: the start waits
    /// for it, and comes up once it gives one.
    /// </summary>
    [Test]
    public async Task AProbeThatIsWrongAtFirst_IsAskedAgain()
    {
        _rig.TiltProbe.Refuse(TemperatureFault.PowerOnValue);
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.PassUntilReadingsCountAsync();
        await _rig.PassAsync(HeadRig.PassesToTheBound);
        await HeadRig.StaysOpenAsync(start, "with a wrong answer");

        _rig.TiltProbe.Show(25);
        await _rig.NextRoundAsync();

        Assert.That(await HeadRig.ReasonOfAsync(start), Is.Null);
    }

    /// <summary>One that never gives a true temperature ends the start at the stale age, by its own reason.</summary>
    [Test]
    public async Task AProbeThatStaysWrong_EndsTheStartAtTheStaleAge()
    {
        _rig.TiltProbe.Refuse(TemperatureFault.PowerOnValue);
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.FirstPassAsync();

        await _rig.PassAsync(HeadRig.PassesToTheStaleAge - 1);
        await HeadRig.StaysOpenAsync(start, "just before the stale age");

        await _rig.PassAsync(1);
        Assert.That(await HeadRig.ReasonOfAsync(start), Is.EqualTo(PartReason.BadReadings));
    }

    /// <summary>
    /// A steady head that only waits for a probe is knocked as the start's time runs out. The probe is what it waited
    /// for, so that is what its caller hears and the note says. The note has no volts, since the last pass saw the
    /// knock.
    /// </summary>
    [TestCase(AimAxis.Pan, PartReason.NoResponse)]
    [TestCase(AimAxis.Tilt, PartReason.BadReadings)]
    public async Task AHeadKnockedAtTheLastMoment_KeepsTheProbesReason(AimAxis missing, PartReason reason)
    {
        if (reason is PartReason.NoResponse) _hung = _rig.ProbeOf(missing).HangRead();
        else _rig.ProbeOf(missing).Refuse(TemperatureFault.PowerOnValue);
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.FirstPassAsync();
        await _rig.PassAsync(HeadRig.PassesToTheStaleAge - 1);
        await HeadRig.StaysOpenAsync(start, "one pass early");

        _rig.Pan.TurnByHandTo(10);
        await _rig.PassAsync(1);

        Assert.That(await HeadRig.ReasonOfAsync(start), Is.EqualTo(reason));
        var note = _rig.Journal.WaitForStarts(1).Single();
        Assert.That((note.Finding, note.Reason), Is.EqualTo((HeadFinding.StartNotKnownCool, (PartReason?)reason)));
        Assert.That((note.Pan.SettledVolts, note.Tilt.SettledVolts), Is.EqualTo(((double?)null, (double?)null)));
        Assert.That(_rig.Writes, Is.Empty);
    }

    /// <summary>
    /// The first cool sample comes in with the start's last pass. It brings up a head that stands still, but not one
    /// that was knocked just before, since nobody has seen that one steady where it is now.
    /// </summary>
    [Test]
    public async Task ACoolSampleAsTheHeadIsKnocked_DoesNotPassTheStart([Values] bool isKnocked)
    {
        // Away from home, so the aim tells whether the head was found.
        _rig.Pan.TurnByHandTo(7);
        _rig.TiltProbe.Refuse(TemperatureFault.PowerOnValue);
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.FirstPassAsync();

        // The round that begins at 6 s waits at the pan's probe, and is still in time at the start's last pass.
        await _rig.PassAsync(HeadRig.PassesToARound * 3 - 1);
        _hung = _rig.PanProbe.HangRead();
        await _rig.PassAsync(HeadRig.PassesToTheStaleAge - HeadRig.PassesToARound * 3);
        Assert.That(_rig.PanProbe.IsHanging, Is.True);
        _rig.TiltProbe.Show(25);
        await HeadRig.StaysOpenAsync(start, "one pass early");
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.BadReadings));
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(7, 0)));

        if (isKnocked) _rig.Pan.TurnByHandTo(17);
        await _rig.AnswerAsync(_hung);

        PartReason? reason = isKnocked ? PartReason.PositionLost : null;
        Assert.That(await HeadRig.ReasonOfAsync(start), Is.EqualTo(reason));
        var note = _rig.Journal.WaitForStarts(1).Single();
        Assert.That((note.Finding, note.Reason),
            Is.EqualTo((isKnocked ? HeadFinding.StartNeverSteady : HeadFinding.StartPassed, reason)));

        await _rig.PassAsync(HeadRig.PassesToSettle);
        await _rig.AssertHeadAndSupplyAsync(null, "once it has stood steady");
        Assert.That(_rig.Writes, Is.Empty);
    }

    /// <summary>
    /// A start that failed says the same when it is asked again, though the head has recovered since, unless the head
    /// was stopped. One that came up is not ready any more once a motor is too warm.
    /// </summary>
    [TestCase(true, false, PartReason.NoResponse)]
    [TestCase(true, true, PartReason.ProtectionLockout)]
    [TestCase(false, false, PartReason.Overheated)]
    public async Task AStartIsDecidedOnce_ButNeverReadyForABadHead(bool isSilent, bool isStopped, PartReason again)
    {
        if (isSilent) _hung = _rig.PanProbe.HangRead();
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        Assert.That(await _rig.FinishAsync(start, HeadRig.PassesToTheStaleAge),
            Is.EqualTo(isSilent ? PartReason.NoResponse : null));

        if (!isSilent) _rig.PanProbe.Show(55);
        _hung?.LetGo();
        await _rig.NextRoundAsync();
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(isSilent ? null : PartReason.Overheated));
        if (isStopped) await _rig.Driver.StopAsync(CancellationToken.None).WaitAsync(HeadRig.Patience);

        Assert.That(await HeadRig.ReasonOfAsync(_rig.Driver.QualifyAsync(CancellationToken.None)),
            Is.EqualTo(again));
        Assert.That(_rig.Journal.WaitForStarts(1), Has.Count.EqualTo(1));
    }

    /// <summary>
    /// A start that failed keeps its own reason when it is asked again, though stalls have locked the head out since.
    /// Only a stop, which gives that same reason, would change what it says.
    /// </summary>
    [Test]
    public async Task AStartThatFailed_SaysTheSame_ThoughStallsLockedTheHeadOutSince()
    {
        await using var rig = new HeadRig(AimAngles.Home, HeadSamples.Limits(stallsToLockout: 1));
        var silent = rig.PanProbe.HangRead();
        Assert.That(await rig.FinishAsync(rig.Driver.QualifyAsync(CancellationToken.None),
            HeadRig.PassesToTheStaleAge), Is.EqualTo(PartReason.NoResponse));

        silent.LetGo();
        await rig.NextRoundAsync();
        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.Null, "once the probe has answered");

        rig.Pan.Freeze();
        await rig.TurnAsync(30, 10);
        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.ProtectionLockout));

        Assert.That(await HeadRig.ReasonOfAsync(rig.Driver.QualifyAsync(CancellationToken.None)),
            Is.EqualTo(PartReason.NoResponse), "asked again");
        rig.Journal.WaitForTurns(1);
        Assert.That(rig.Journal.WaitForStarts(1), Has.Count.EqualTo(1));
    }

    /// <summary>
    /// A head that is stopped after its start was decided, and before its caller has heard, says that it was stopped
    /// and not what the start had found.
    /// </summary>
    [Test]
    public async Task AStopBeforeTheCallerHears_WinsOverTheStartsOwnReason()
    {
        _rig.TiltProbe.Refuse(TemperatureFault.PowerOnValue);
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        var busy = new BusyCaller();
        var late = busy.Call(() => _rig.Driver.QualifyAsync(CancellationToken.None));
        Assert.That(await _rig.FinishAsync(start, HeadRig.PassesToTheStaleAge), Is.EqualTo(PartReason.BadReadings));

        var goOn = await busy.Next.WaitAsync(HeadRig.Patience);
        await _rig.Driver.StopAsync(CancellationToken.None).WaitAsync(HeadRig.Patience);
        goOn();

        Assert.That(await HeadRig.ReasonOfAsync(late), Is.EqualTo(PartReason.ProtectionLockout));
    }

    /// <summary>A head that can't be found fails its start in its own time, and doesn't wait for a probe.</summary>
    [Test]
    public async Task AHeadThatIsLost_DoesNotWaitForAProbe()
    {
        _hung = _rig.PanProbe.HangRead();
        _rig.Tilt.Wander(3);
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.PassUntilReadingsCountAsync();

        await _rig.PassAsync(HeadRig.PassesToTheBound);

        Assert.That(await HeadRig.ReasonOfAsync(start), Is.EqualTo(PartReason.PositionLost));
    }

    /// <summary>
    /// With both motors off and a probe's read hung, the head's stop waits for that read until its token ends, and
    /// fails with it. Once the read has come back a stop ends well.
    /// </summary>
    [Test]
    public async Task TheHeadsStop_FailsWithItsToken_WithATemperatureReadHung()
    {
        await _rig.StartAsync();
        await HangTheNextRoundAsync();
        using var givingUp = new CancellationTokenSource();

        var stop = _rig.Driver.StopAsync(givingUp.Token);
        _rig.WaitForStops((2, 2));
        await HeadRig.StaysOpenAsync(stop, "with a read hung");
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));

        await givingUp.CancelAsync();
        Assert.That(() => stop.WaitAsync(HeadRig.Patience), Throws.InstanceOf<OperationCanceledException>());

        _hung!.LetGo();
        Assert.That(() => _rig.Driver.StopAsync(CancellationToken.None).WaitAsync(HeadRig.Patience), Throws.Nothing);
    }

    /// <summary>
    /// A motor that can't be stopped is said at once, without waiting for a probe's read that hangs too.
    /// </summary>
    [Test]
    public async Task AMotorThatCantBeStopped_IsSaidBeforeATemperatureReadHung()
    {
        await _rig.StartAsync();
        await HangTheNextRoundAsync();
        _rig.Tilt.FailWrites();

        Assert.That(await HeadRig.ReasonOfAsync(_rig.Driver.StopAsync(CancellationToken.None)),
            Is.EqualTo(PartReason.HardwareFault));
    }

    /// <summary>
    /// A probe that hangs holds up neither the loop nor a turn: while its last answer is fresh the head still lands.
    /// </summary>
    [Test]
    public async Task AReadThatHangs_HoldsUpNoTurn()
    {
        await _rig.StartAsync();
        await HangTheNextRoundAsync();

        Assert.That(await _rig.TurnAsync(30, 10), Is.Null);
    }

    /// <summary>Lets passes go by until a round has begun whose first read hangs.</summary>
    private async Task HangTheNextRoundAsync()
    {
        _hung = _rig.PanProbe.HangRead();
        await _rig.NextRoundAsync();
        Assert.That(_rig.PanProbe.IsHanging, Is.True);
    }

    /// <summary>A caller that is too busy to go on after what it waited for, until the test says so.</summary>
    private sealed class BusyCaller : SynchronizationContext
    {
        private readonly TaskCompletionSource<Action> _next = new();

        /// <summary>Done once what it waited for is there, with what makes it go on.</summary>
        public Task<Action> Next => _next.Task;

        /// <summary>Makes this call as the busy caller.</summary>
        public Task Call(Func<Task> call)
        {
            var before = Current;
            SetSynchronizationContext(this);
            try
            {
                return call();
            }
            finally
            {
                SetSynchronizationContext(before);
            }
        }

        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object? state) => _next.TrySetResult(() => d(state));
    }
}
