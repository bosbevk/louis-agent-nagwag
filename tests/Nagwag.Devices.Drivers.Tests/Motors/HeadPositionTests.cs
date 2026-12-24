using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors;

/// <summary>
/// The head's driver knows where the head stands only from steady readings of both angles. Without them it refuses
/// every aim, stops both motors, and finds the head again without sending a pulse.
/// </summary>
public sealed class HeadPositionTests
{
    /// <summary>What can go wrong with one motor's angle wire, and never ends by itself.</summary>
    private static readonly TestCaseData<Action<PretendServo>>[] BadWires =
    [
        new(servo => servo.FailReads()) { TestName = "ALostPosition_StopsBothMotors(unreadable)" },
        new(servo => servo.StickWireAt(3.41)) { TestName = "ALostPosition_StopsBothMotors(out of range)" },
        new(servo => servo.StickWireAt(3.355)) { TestName = "ALostPosition_StopsBothMotors(past any pulse)" },
        new(servo => servo.Wander(2)) { TestName = "ALostPosition_StopsBothMotors(never steady)" }
    ];

    private HeadRig _rig = null!;

    /// <summary>A head at rest, with a driver that hasn't started.</summary>
    [SetUp]
    public void FitTheHead() => _rig = new HeadRig();

    /// <summary>Lets go of the head.</summary>
    [TearDown]
    public async Task LetTheHeadGo() => await _rig.DisposeAsync();

    /// <summary>
    /// The start only looks: the aim is where the head already stands, and no motor is sent home or anywhere else.
    /// </summary>
    [Test]
    public async Task AtTheStart_NoPulseIsWritten_AndAimIsTheReading()
    {
        Assert.That(_rig.Driver.Aim, Is.EqualTo(AimAngles.Home), "before the start");

        Assert.That(await _rig.StartAsync(), Is.Null);

        Assert.That(_rig.Driver.Aim, Is.EqualTo(HeadRig.Resting));
        Assert.That(_rig.Writes, Is.Empty);
    }

    /// <summary>
    /// An aim past either end of either axis's reach is refused as out of reach, and no pulse is sent for it. One on
    /// its corners lands.
    /// </summary>
    [Test]
    public async Task AnAimPastTheReach_IsRefused_AndTurnsNothing()
    {
        await _rig.StartAsync();

        AimAngles[] past = [new(36, 0), new(-36, 0), new(0, 36), new(0, -36)];
        foreach (var aim in past)
        {
            Assert.That(() => _rig.Driver.AimAtAsync(aim, CancellationToken.None),
                Throws.InstanceOf<ArgumentOutOfRangeException>(), aim.ToString());
        }

        await _rig.PassAsync(3);
        Assert.That(_rig.Writes, Is.Empty);
        Assert.That(await _rig.TurnAsync(35, -35), Is.Null);
        Assert.That(await _rig.TurnAsync(-35, 35), Is.Null);
    }

    /// <summary>
    /// A settled head whose wire can't be read, reads past its motor's own ends, reads an angle no pulse stands for, or
    /// never settles again, is lost: both motors are told to stop, and the next aim is refused. The aim stays where the
    /// head was last known to stand.
    /// </summary>
    [TestCaseSource(nameof(BadWires))]
    public async Task ALostPosition_StopsBothMotors_AndRefusesTheNextAim(Action<PretendServo> goWrong)
    {
        await _rig.StartAsync();
        var (pan, tilt) = _rig.Stops;
        goWrong(_rig.Pan);

        await _rig.PassAsync(HeadRig.PassesToTheBound + 1);
        _rig.WaitForReason(PartReason.PositionLost);
        await _rig.PassAsync(1);

        Assert.That(_rig.Pan.Stops, Is.GreaterThan(pan));
        Assert.That(_rig.Tilt.Stops, Is.GreaterThan(tilt));
        Assert.That(_rig.Pulses, Is.EqualTo((PulseState.Off, PulseState.Off)));
        Assert.That(await _rig.ReasonOfAimAsync(36, 0), Is.EqualTo(PartReason.PositionLost));
        Assert.That(_rig.Driver.Aim, Is.EqualTo(HeadRig.Resting));
        Assert.That(_rig.Writes, Is.Empty);
    }

    /// <summary>A wire that says the last angle a pulse still stands for says where the head is.</summary>
    [Test]
    public async Task AWireAtTheLongestPulsesAngle_IsAKnownPosition()
    {
        _rig.Pan.StickWireAt(3.3);

        Assert.That(await _rig.StartAsync(), Is.Null);

        Assert.That(_rig.Driver.Aim, Is.EqualTo(HeadRig.Resting with { PanDegrees = 90 }));
    }

    /// <summary>
    /// A head whose readings wander ends its start as lost, at the bound and not before. The loop goes on watching, so
    /// once the readings are quiet the head is found, with no pulse sent.
    /// </summary>
    [Test]
    public async Task AStartThatNeverSettles_FailsAtTheSettleBound_AndMayClearLater()
    {
        _rig.Pan.Wander(2);
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.PassUntilReadingsCountAsync();

        await _rig.PassAsync(HeadRig.PassesToTheBound - 1);
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.NoResponse), "still settling");
        await HeadRig.StaysOpenAsync(start, "still settling");

        await _rig.PassAsync(1);
        Assert.That(await HeadRig.ReasonOfAsync(start), Is.EqualTo(PartReason.PositionLost));

        _rig.Pan.Mend();
        await _rig.PassAsync(HeadRig.PassesToSettle + 1);
        _rig.WaitForReason(null);
        Assert.That(_rig.Driver.Aim, Is.EqualTo(HeadRig.Resting));
        Assert.That(_rig.Writes, Is.Empty);
    }

    /// <summary>A head that settles in the last pass before the bound still comes up.</summary>
    [Test]
    public async Task AStartThatSettlesJustInTime_ComesUp()
    {
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.PassUntilReadingsCountAsync();

        // The last wandering reading is an astray one, so the steady run begins only after the mend.
        int lastPass = HeadRig.PassesToTheBound - 1;
        _rig.Pan.Wander(2);
        await _rig.PassAsync(lastPass - HeadRig.PassesToSettle - 1);
        _rig.Pan.Mend();
        await _rig.PassAsync(HeadRig.PassesToSettle);
        await HeadRig.StaysOpenAsync(start, "one pass early");
        await _rig.PassAsync(1);

        Assert.That(await HeadRig.ReasonOfAsync(start), Is.Null);
        Assert.That(_rig.Driver.Aim, Is.EqualTo(HeadRig.Resting));
    }

    /// <summary>
    /// A start its caller gives up on is a stop: it ends as a cancellation, each motor is told to stop once more, and
    /// a head that settles afterwards never makes this driver ready.
    /// </summary>
    [Test]
    public async Task AStartGivenUpOn_NeverMakesTheHeadReady()
    {
        _rig.Pan.Wander(2);
        using var givingUp = new CancellationTokenSource();
        var start = _rig.Driver.QualifyAsync(givingUp.Token);
        await _rig.PassUntilReadingsCountAsync();
        await _rig.PassAsync(HeadRig.PassesToTheBound / 2);
        var (pan, tilt) = _rig.Stops;

        await givingUp.CancelAsync();
        Assert.That(() => start.WaitAsync(HeadRig.Patience), Throws.InstanceOf<OperationCanceledException>());
        _rig.WaitForStops((pan + 1, tilt + 1));

        _rig.Pan.Mend();
        _rig.Clock.Advance(HeadLimits.Provisional.SteadyTime * 10);
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.ProtectionLockout));
        Assert.That(await _rig.ReasonOfAimAsync(10, 0), Is.EqualTo(PartReason.ProtectionLockout));
        Assert.That(_rig.Stops, Is.EqualTo((pan + 1, tilt + 1)));
    }

    /// <summary>
    /// A caller that gave up just as the head settled is still heard: the start looks once more before it says it is
    /// ready, and stops the head.
    /// </summary>
    [Test]
    public async Task AStartGivenUpOnAsTheHeadSettles_StopsTheHeadToo()
    {
        await _rig.StartAsync();

        var givenUp = new CancellationToken(canceled: true);
        Assert.That(() => _rig.Driver.QualifyAsync(givenUp), Throws.InstanceOf<OperationCanceledException>());

        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.ProtectionLockout));
        _rig.WaitForStops((2, 2));
    }

    /// <summary>
    /// A lost head is told to stop in every pass, and those stops don't hold it back: one steady run of readings finds
    /// it, not one good reading, and no pulse is sent. The next aim then lands.
    /// </summary>
    [Test]
    public async Task ALostPosition_ClearsOnASteadyReading_WithNoPulseWritten()
    {
        await _rig.StartAsync();
        var (pan, tilt) = _rig.Stops;

        _rig.Tilt.FailReads();
        await _rig.PassAsync(3);
        _rig.Tilt.Mend();
        await _rig.PassAsync(HeadRig.PassesToSettle);
        int passesLost = 3 + HeadRig.PassesToSettle;

        // The first good pass begins the run, so it takes one more pass than the steady time holds.
        _rig.WaitForStops((pan + passesLost, tilt + passesLost));
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.PositionLost), "one pass early");

        await _rig.PassAsync(1);
        _rig.WaitForReason(null);
        await _rig.PassAsync(2);
        Assert.That(_rig.Stops, Is.EqualTo((pan + passesLost, tilt + passesLost)), "none once it is found");
        Assert.That(_rig.Writes, Is.Empty);

        Assert.That(await _rig.TurnAsync(30, 10), Is.Null, "the next aim");
    }

    /// <summary>
    /// A loop that stood still for two seconds has lost the head, and good readings from before the gap don't count
    /// towards finding it. The switch has opened by then, so that takes its power back for a while and a whole new
    /// steady run.
    /// </summary>
    [Test]
    public async Task ALostPosition_AfterAGapInThePasses_ClearsOnlyOnAWholeNewRun()
    {
        await _rig.StartAsync();
        int answered = _rig.Tilt.AnsweredReads;

        _rig.Clock.Advance(TimeSpan.FromSeconds(2));
        _rig.WaitForReason(PartReason.PositionLost);
        Assert.That(() => _rig.Tilt.AnsweredReads, Is.GreaterThan(answered).After(1000, 1));

        for (int pass = 1; pass < HeadRig.PassesFromPowerToSteady; pass++)
        {
            await _rig.PassAsync(1);
            _rig.WaitForReason(PartReason.PositionLost);
        }

        // A tick may be due after the gap, so the power is first seen at that very moment or one pass later.
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.PositionLost));
        await _rig.PassAsync(2);
        _rig.WaitForReason(null);
        Assert.That(_rig.Writes, Is.Empty);
    }

    /// <summary>A wire that comes and goes, never good for a whole steady run, leaves the head lost.</summary>
    [Test]
    public async Task ALostPosition_StaysLost_WhileItsWireFlickers()
    {
        await _rig.StartAsync();

        for (int flicker = 0; flicker < 5; flicker++)
        {
            _rig.Pan.FailReads();
            await _rig.PassAsync(1);
            _rig.WaitForReason(PartReason.PositionLost);

            _rig.Pan.Mend();
            await _rig.PassAsync(HeadRig.PassesToSettle - 1);
            Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.PositionLost));
        }
    }
}
