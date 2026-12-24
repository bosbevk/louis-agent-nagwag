using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Drivers.Tests.Clocks;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors.Notes;

/// <summary>
/// Each start of the head leaves one note of how its check ended, and says how long the switch in the motors' supply
/// took to open.
/// </summary>
public sealed class HeadStartNotesTests
{
    /// <summary>The switch closes this long after its first edge, so the first edge isn't also the last.</summary>
    private static readonly TimeSpan SwitchClosesAfter = TimeSpan.FromSeconds(0.15);

    /// <summary>How a start can go, one for each way it can end and for each way it can come to that.</summary>
    public enum Start
    {
        /// <summary>Nothing is wrong.</summary>
        Good,

        /// <summary>The switch never closes, and both angle wires read near 0 V.</summary>
        SwitchStuckOpen,

        /// <summary>The switch never closes, and neither angle can be read.</summary>
        SwitchStuckOpenAndWiresDead,

        /// <summary>The switch never opens.</summary>
        SwitchStuckClosed,

        /// <summary>The switch opens almost at once after its last edge.</summary>
        SwitchOpensTooSoon,

        /// <summary>The first edge can't be made.</summary>
        HeartbeatThrows,

        /// <summary>The sense can't be read, once, as the power should be there.</summary>
        SenseThrows,

        /// <summary>The power is good, and neither angle can be read.</summary>
        WiresDead,

        /// <summary>The pan can't be stopped.</summary>
        StopFails,

        /// <summary>The pan's motor is too warm.</summary>
        TooWarm,

        /// <summary>The tilt's probe never gives a true temperature.</summary>
        ProbeWrong,

        /// <summary>The caller leaves while the switch is being checked.</summary>
        GivenUp
    }

    private HeadRig _rig = null!;
    private HungCall? _hung;

    /// <summary>
    /// A head at rest behind a switch that takes its time to close, on a board two hours ahead of UTC.
    /// </summary>
    [SetUp]
    public void FitTheHead()
    {
        // Ahead of UTC, or a note written in local time would pass for one in UTC.
        var clock = new FakeTimeProvider();
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("ahead", TimeSpan.FromHours(2), null, null));

        _rig = new HeadRig(clock: clock, switchClosesAfter: SwitchClosesAfter);
    }

    /// <summary>Lets go of a call that still hangs, and of the head.</summary>
    [TearDown]
    public async Task LetTheHeadGo()
    {
        _hung?.LetGo();
        _hung = null;
        await _rig.DisposeAsync();
    }

    /// <summary>
    /// However a start ends, one note is there by then, with a code of that ending's own, the reason its caller hears
    /// and a time in UTC. A journal that throws at it changes nothing.
    /// </summary>
    [TestCase(Start.Good, HeadFinding.StartPassed, null)]
    [TestCase(Start.SwitchStuckOpen, HeadFinding.StartPowerNeverCame, PartReason.HardwareFault)]
    [TestCase(Start.SwitchStuckOpenAndWiresDead, HeadFinding.StartPowerNeverCame, PartReason.HardwareFault)]
    [TestCase(Start.SwitchStuckClosed, HeadFinding.StartPowerStayedOn, PartReason.HardwareFault)]
    [TestCase(Start.SwitchOpensTooSoon, HeadFinding.StartPowerWentTooSoon, PartReason.HardwareFault)]
    [TestCase(Start.HeartbeatThrows, HeadFinding.StartSupplyLineFailed, PartReason.HardwareFault)]
    [TestCase(Start.SenseThrows, HeadFinding.StartSupplyLineFailed, PartReason.HardwareFault)]
    [TestCase(Start.WiresDead, HeadFinding.StartNeverSteady, PartReason.PositionLost)]
    [TestCase(Start.StopFails, HeadFinding.StartStopFailed, PartReason.HardwareFault)]
    [TestCase(Start.TooWarm, HeadFinding.StartNotKnownCool, PartReason.Overheated)]
    [TestCase(Start.ProbeWrong, HeadFinding.StartNotKnownCool, PartReason.BadReadings)]
    [TestCase(Start.GivenUp, HeadFinding.StartGivenUp, null)]
    public async Task EachStart_WritesOneNote_SayingHowItsCheckEnded(Start start, HeadFinding finding,
        PartReason? reason)
    {
        var heard = await PlayAsync(_rig, start);
        var written = OnlyNoteOf(_rig);
        Assert.That(written.Finding, Is.EqualTo(finding));
        Assert.That((heard, written.Reason), Is.EqualTo((reason, reason)));
        Assert.That(written.EndedUtc, Is.EqualTo(_rig.Clock.GetUtcNow()).Within(HeadLimits.Provisional.LoopPeriod));
        Assert.That(written.EndedUtc.Offset, Is.EqualTo(TimeSpan.Zero));
        Assert.That((written.Asked, written.Took), Is.EqualTo(((AimAngles?)null, (TimeSpan?)null)));
        Assert.That(_rig.Writes, Is.Empty);

        // The same once more, with a journal that throws.
        await using var other = new HeadRig(switchClosesAfter: SwitchClosesAfter);
        other.Journal.Break();
        Assert.That(await PlayAsync(other, start), Is.EqualTo(heard), "with a journal that throws");
        Assert.That(other.Driver.State.CheckHealth(), Is.EqualTo(_rig.Driver.State.CheckHealth()));
        Assert.That(other.Driver.Aim, Is.EqualTo(_rig.Driver.Aim));
    }

    /// <summary>
    /// A head that is stopped during its start leaves the same code as a caller who gives up. Its reason, that the head
    /// was stopped, is what tells the two apart.
    /// </summary>
    [Test]
    public async Task AHeadStoppedDuringItsStart_SaysSo()
    {
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.FirstPassAsync();

        await _rig.Driver.StopAsync(CancellationToken.None).WaitAsync(HeadRig.Patience);

        Assert.That(await HeadRig.ReasonOfAsync(start), Is.EqualTo(PartReason.ProtectionLockout));
        var note = OnlyNoteOf(_rig);
        Assert.That((note.Finding, note.Reason),
            Is.EqualTo((HeadFinding.StartGivenUp, (PartReason?)PartReason.ProtectionLockout)));
    }

    /// <summary>
    /// A loop that breaks on something nobody foresaw, just after an edge, ends its start as one that was never steady,
    /// and blames no motor for its warmth. Both motors are told to stop as it goes, and no edge comes after it.
    /// </summary>
    [Test]
    public async Task ALoopThatBreaks_EndsTheStartAsNeverSteady()
    {
        var clock = new BrokenClock();
        await using var rig = new HeadRig(clock: clock, switchClosesAfter: SwitchClosesAfter);
        rig.Switch.RunAfterEachEdge(() =>
        {
            if (rig.Switch.Edges == 2) clock.BreakOnThisThread();
        });
        var start = rig.Driver.QualifyAsync(CancellationToken.None);
        await rig.FirstPassAsync();
        var lastStop = rig.Pan.HangWrite();

        // The second pass, after which the clock stands still, so only the break can end the start.
        rig.MoveTheClock(HeadLimits.Provisional.LoopPeriod);
        await lastStop.Reached.WaitAsync(HeadRig.Patience);
        Assert.That(rig.Driver.State.CheckPosition().Reason, Is.EqualTo(PartReason.PositionLost),
            "while the last stop hangs");
        lastStop.LetGo();

        Assert.That(await HeadRig.ReasonOfAsync(start), Is.EqualTo(PartReason.PositionLost));
        var note = OnlyNoteOf(rig);
        Assert.That((note.Finding, note.Reason, note.SwitchOpenedAfter),
            Is.EqualTo((HeadFinding.StartNeverSteady, (PartReason?)PartReason.PositionLost, (TimeSpan?)null)));
        Assert.That(rig.Stops, Is.EqualTo((2, 2)));
        Assert.That(rig.Switch.Edges, Is.EqualTo(2));
    }

    /// <summary>
    /// A switch that opened as it should and then never closes again has failed its check, but its note still says how
    /// long it took to open.
    /// </summary>
    [Test]
    public async Task APowerThatNeverComesBack_StillSaysHowLongTheSwitchTookToOpen()
    {
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.FirstPassAsync();
        await _rig.PassAsync((int)(SwitchClosesAfter / HeadLimits.Provisional.LoopPeriod));
        while (_rig.Switch.IsClosed) await _rig.PassAsync(1);
        _rig.Switch.StickOpen();

        Assert.That(await _rig.FinishAsync(start), Is.EqualTo(PartReason.HardwareFault));
        var note = OnlyNoteOf(_rig);
        Assert.That(note.Finding, Is.EqualTo(HeadFinding.StartPowerNeverCame));
        AssertItOpenedInTime(note);
    }

    /// <summary>
    /// The note of a start that came up says where both motors stand, to more than two decimals of a volt, and how
    /// long the switch took to open from its last edge.
    /// </summary>
    [Test]
    public async Task APassedStartsNote_SaysWhereBothMotorsStand_AndHowLongTheSwitchTookToOpen()
    {
        await PlayAsync(_rig, Start.Good);

        var note = OnlyNoteOf(_rig);
        Assert.That(note.Pan.SettledVolts, Is.EqualTo(1.778).Within(0.005));
        Assert.That(note.Tilt.SettledVolts, Is.EqualTo(1.577).Within(0.005));
        Assert.That(note.Pan.SettledDegrees, Is.EqualTo(7).Within(0.001));
        Assert.That(note.Tilt.SettledDegrees, Is.EqualTo(-4).Within(0.001));
        AssertItOpenedInTime(note);
    }

    /// <summary>
    /// A start that ends on a head nobody can find still says how long the switch took to open, since the power went
    /// off and came back. The supply is well.
    /// </summary>
    [Test]
    public async Task AStartThatNeverSettles_StillSaysHowLongTheSwitchTookToOpen()
    {
        await PlayAsync(_rig, Start.WiresDead);

        var note = OnlyNoteOf(_rig);
        AssertItOpenedInTime(note);
        Assert.That(note.Pan, Is.EqualTo(new HeadNote.Motor(null, null, 0)));
        Assert.That(_rig.Switch.IsPowerOn(), Is.True, "the power is back");
        Assert.That(_rig.Driver.State.CheckHealth(),
            Is.EqualTo(new[]
            {
                new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.PositionLost),
                PartHealth.Ok(DevicePart.ServoSupply)
            }));
    }

    /// <summary>
    /// When the power never came or never went, or one of the switch's wires threw, the note has no time. Both rows of
    /// health say so from then on, however long the head goes on standing there, and an aim is refused with it.
    /// </summary>
    [TestCase(Start.SwitchStuckOpen)]
    [TestCase(Start.SwitchStuckOpenAndWiresDead)]
    [TestCase(Start.SwitchStuckClosed)]
    [TestCase(Start.HeartbeatThrows)]
    [TestCase(Start.SenseThrows)]
    public async Task ASwitchThatFailedItsCheck_StaysAFault(Start start)
    {
        await PlayAsync(_rig, start);

        Assert.That(OnlyNoteOf(_rig).SwitchOpenedAfter, Is.Null);
        await _rig.AssertHeadAndSupplyAsync(PartReason.HardwareFault, "as the start ends");
        await _rig.PassAsync(HeadRig.PassesToTheBound + 10);
        await _rig.AssertHeadAndSupplyAsync(PartReason.HardwareFault, "long after it");

        Assert.That(await _rig.ReasonOfAimAsync(30, 10), Is.EqualTo(PartReason.HardwareFault));
        Assert.That(_rig.Driver.Aim, Is.EqualTo(AimAngles.Home));
        Assert.That(_rig.Writes, Is.Empty);
    }

    /// <summary>
    /// A head that comes up and stands there writes nothing more, and a turn after that adds only its own.
    /// </summary>
    [Test]
    public async Task ARunningHead_WritesNoSecondStartNote()
    {
        await PlayAsync(_rig, Start.Good);
        await _rig.PassAsync(100);
        Assert.That(await HeadRig.ReasonOfAsync(_rig.Driver.QualifyAsync(CancellationToken.None)), Is.Null);

        // Notes come in order, so one that came before the turn's would stand before it.
        await _rig.TurnAsync(30, 10);
        Assert.That(_rig.Journal.WaitForNotes(2).Select(note => note.Finding),
            Is.EqualTo(new[] { HeadFinding.StartPassed, HeadFinding.TurnLanded }));
    }

    /// <summary>
    /// The time to open runs from before the last edge's call, so a call that comes back late makes the note no
    /// shorter than the switch really took.
    /// </summary>
    [Test]
    public async Task TheOpeningTime_CountsAPauseInsideTheLastEdge([Values] bool pauses)
    {
        await using var rig = new HeadRig();
        long startedAt = rig.Clock.GetTimestamp();
        var edgesAt = new List<TimeSpan>();
        rig.Switch.RunBeforeEachEdge(() => edgesAt.Add(rig.Clock.GetElapsedTime(startedAt)));
        rig.Switch.RunAfterEachEdge(() =>
        {
            if (pauses && edgesAt.Count == 1) rig.MoveTheClock(TimeSpan.FromSeconds(0.1));
        });

        var start = rig.Driver.QualifyAsync(CancellationToken.None);
        await rig.FirstPassAsync();

        // The pause has left one tick due, so the second pass comes with no other.
        if (pauses)
            Assert.That(() => rig.Driver.PassesEnded,
                Is.EqualTo(2).After(HeadRig.Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);

        Assert.That(await rig.FinishAsync(start), Is.Null);
        var secondLookOff = HeadRig.SwitchOpensAfter + HeadLimits.Provisional.LoopPeriod;
        Assert.That(edgesAt[..2], Is.EqualTo(new[] { TimeSpan.Zero, secondLookOff }),
            "the slow edge was the last before the power was gone");
        AssertItOpenedInTime(OnlyNoteOf(rig));
    }

    /// <summary>
    /// Power that goes in a start costs the head its position. That is noted right behind the start's own note once the
    /// caller gives up, though the stop it led to still hangs.
    /// </summary>
    [Test]
    public async Task PowerLostInAStartThatIsGivenUp_IsNoted_WhileItsStopHangs()
    {
        // The switch has passed its check by then, and the wires have only just their power back.
        await using var rig = new HeadRig();
        using var givingUp = new CancellationTokenSource();
        var start = rig.Driver.QualifyAsync(givingUp.Token);
        await rig.FirstPassAsync();
        await rig.PassAsync(HeadRig.PassesUntilReadingsCount - 1);

        rig.Switch.StickOpen();
        _hung = rig.Pan.HangWrite();
        rig.MoveTheClock(HeadLimits.Provisional.LoopPeriod);
        await _hung.Reached.WaitAsync(HeadRig.Patience);
        var foundUtc = rig.Clock.GetUtcNow();
        await givingUp.CancelAsync();
        Assert.That(() => start.WaitAsync(HeadRig.Patience), Throws.InstanceOf<OperationCanceledException>());

        var noted = rig.Journal.WaitForNotes(2);
        Assert.That(noted[0].Finding, Is.EqualTo(HeadFinding.StartGivenUp));
        Assert.That((noted[1].Reason, noted[1].Axis, noted[1].EndedUtc),
            Is.EqualTo((PartReason.PositionLost, (AimAxis?)null, foundUtc)));
    }

    /// <summary>The one note of this head's start, once it is there.</summary>
    private static HeadNote OnlyNoteOf(HeadRig rig) => rig.Journal.WaitForStarts(1).Single();

    /// <summary>Holds that this note's time is the pretend switch's own, or at most one pass more.</summary>
    private static void AssertItOpenedInTime(HeadNote note) =>
        Assert.That(note.SwitchOpenedAfter,
            Is.InRange(HeadRig.SwitchOpensAfter, HeadRig.SwitchOpensAfter + HeadLimits.Provisional.LoopPeriod));

    /// <summary>
    /// Starts this head, makes the start go this way, and gives what its caller heard once it has ended: a reason, or
    /// none for one that came up or was given up on.
    /// </summary>
    private static async Task<PartReason?> PlayAsync(HeadRig rig, Start way)
    {
        GoWrong(rig, way);
        using var givingUp = new CancellationTokenSource();
        var start = rig.Driver.QualifyAsync(givingUp.Token);
        await rig.FirstPassAsync();

        if (way is Start.SenseThrows)
        {
            // The next pass is the first one that should see the power.
            await rig.PassAsync((int)(SwitchClosesAfter / HeadLimits.Provisional.LoopPeriod) - 1);
            rig.Switch.FailTheNextLook();
        }

        if (way is Start.SwitchOpensTooSoon)
        {
            // One pass has seen the power by then, and one more made no edge.
            await rig.PassAsync((int)(SwitchClosesAfter / HeadLimits.Provisional.LoopPeriod) + 1);
            rig.Switch.StickOpen();
        }

        if (way is Start.GivenUp)
        {
            await givingUp.CancelAsync();
            Assert.That(() => start.WaitAsync(HeadRig.Patience), Throws.InstanceOf<OperationCanceledException>());

            // The caller waits for no stop, and only once the loop has ended does health say the position is lost.
            await rig.Driver.StopAsync(CancellationToken.None).WaitAsync(HeadRig.Patience);
            return null;
        }

        return await rig.FinishAsync(start, HeadRig.PassesToTheStaleAge);
    }

    /// <summary>Makes this go wrong with the head before it starts.</summary>
    private static void GoWrong(HeadRig rig, Start way)
    {
        PretendServo[] deadWires = way is Start.WiresDead or Start.SwitchStuckOpenAndWiresDead
            ? [rig.Pan, rig.Tilt]
            : [];
        foreach (var motor in deadWires) motor.FailReads();

        if (way is Start.SwitchStuckOpen or Start.SwitchStuckOpenAndWiresDead) rig.Switch.StickOpen();
        if (way is Start.SwitchStuckClosed) rig.Switch.StickClosed();
        if (way is Start.HeartbeatThrows) rig.Switch.FailTheNextEdge();
        if (way is Start.StopFails) rig.Pan.FailWrites();
        if (way is Start.TooWarm) rig.PanProbe.Show(55);
        if (way is Start.ProbeWrong) rig.TiltProbe.Refuse(TemperatureFault.PowerOnValue);
    }
}
