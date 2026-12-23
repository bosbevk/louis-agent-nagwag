using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;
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
        await _rig.FirstPassAsync();
        await _rig.PassAsync(HeadRig.PassesToTheBound);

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
        await _rig.FirstPassAsync();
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

    /// <summary>A head that can't be found fails its start in its own time, and doesn't wait for a probe.</summary>
    [Test]
    public async Task AHeadThatIsLost_DoesNotWaitForAProbe()
    {
        _hung = _rig.PanProbe.HangRead();
        _rig.Tilt.Wander(3);
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.FirstPassAsync();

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
}
