using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Drivers.Tests.Clocks;
using Nagwag.Devices.Drivers.Tests.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Motors.Notes;

/// <summary>
/// A fault that is found while the head only holds leaves a note of its own, once, with the motor whose fault it is and
/// the time of the pass that found it. To show that no more came, each test brings another fault and sees that one
/// next.
/// </summary>
public sealed class HeadHoldNotesTests
{
    private static readonly HeadLimits Limits = HeadLimits.Provisional;

    /// <summary>How many passes without power are the switch's fault.</summary>
    private static readonly int PassesToClose = (int)(Limits.SupplyCloseTime / Limits.LoopPeriod);

    /// <summary>What can go wrong while the head holds.</summary>
    public enum Trouble
    {
        /// <summary>The pan's wire can't be read.</summary>
        PanUnread,

        /// <summary>The pan stands off its pulse for too long.</summary>
        Stall,

        /// <summary>The same, and the pan's stop takes a second.</summary>
        StallWithItsStopHeld,

        /// <summary>The same once more, after two stalls before this hold.</summary>
        ThirdStall,

        /// <summary>The pan is too warm.</summary>
        TooWarm,

        /// <summary>The pan's probe says that its line is dead.</summary>
        ProbesLineDead,

        /// <summary>One pass finds no power.</summary>
        NoPowerForOnePass,

        /// <summary>The power goes and stays away.</summary>
        NoPowerForGood,

        /// <summary>One look at the power throws.</summary>
        LookThrows,

        /// <summary>The pan is too warm, and can't be stopped in the pass that finds it.</summary>
        TooWarmAndCantBeStopped,

        /// <summary>One edge of the heartbeat can't be made.</summary>
        EdgeThrows,

        /// <summary>The pan's probe never answers again.</summary>
        ProbeHangs
    }

    private HeadRig _rig = null!;

    /// <summary>A head at rest at home, with a driver that hasn't started.</summary>
    [SetUp]
    public void FitTheHead() => _rig = new HeadRig(AimAngles.Home);

    /// <summary>Lets go of the head.</summary>
    [TearDown]
    public async Task LetTheHeadGo() => await _rig.DisposeAsync();

    /// <summary>
    /// Each fault is noted in the pass that finds it, though nobody asks for a turn or for the head's health. Several
    /// that one pass finds stand in the order in which one led to the next, and a hundred passes later none has come
    /// again.
    /// </summary>
    [Test]
    public async Task AFaultFoundWhileTheHeadHolds_IsNotedOnce([Values] Trouble trouble)
    {
        int before = await HoldAsync(_rig, stallsBefore: trouble is Trouble.ThirdStall ? 2 : 0);
        await _rig.PassAsync(100);

        var told = await StrikeAsync(trouble);
        await _rig.PassAsync(100);

        // Nobody has asked for the head's health until now.
        if (trouble is Trouble.Stall or Trouble.NoPowerForOnePass)
            Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null, "a hundred passes later");

        // No probe is read any more once one hangs for good, so another angle must do then.
        var next = _rig.PanProbe.IsHanging
            ? await LoseTheAngleAsync(_rig, AimAxis.Tilt)
            : await WarmAsync(_rig, AimAxis.Tilt);
        AssertNotedSince(before, [.. told, .. next]);
    }

    /// <summary>
    /// A fault that mends and comes back in the same hold is not news. After a turn that landed it is.
    /// </summary>
    [TestCase(Trouble.PanUnread)]
    [TestCase(Trouble.TooWarm)]
    [TestCase(Trouble.ProbesLineDead)]
    [TestCase(Trouble.NoPowerForOnePass)]
    public async Task AFaultThatComesBack_IsNotedAgainOnlyAfterANewTurn(Trouble trouble)
    {
        int before = await HoldAsync(_rig);
        var first = await StrikeAsync(trouble);
        await MendAsync();
        await StrikeAsync(trouble);
        await MendAsync();

        Assert.That(await _rig.TurnAsync(0, 0), Is.Null, "the next aim");
        var again = await StrikeAsync(trouble);

        _rig.Journal.WaitForHolds(2);
        var notes = _rig.Journal.Notes.Skip(before).ToArray();
        Assert.That(notes.Select(note => note.Finding),
            Is.EqualTo(new[] { HeadFinding.FaultWhileHolding, HeadFinding.TurnLanded, HeadFinding.FaultWhileHolding }));
        Assert.That(new[] { Told.Of(notes[0]), Told.Of(notes[2]) }, Is.EqualTo(first.Concat(again)));
    }

    /// <summary>
    /// A stop that hangs holds back all that comes after it, so the fault it is for is noted before it. Once it is let
    /// go, no second note of that fault comes.
    /// </summary>
    [TestCase(Trouble.TooWarm)]
    [TestCase(Trouble.Stall)]
    [TestCase(Trouble.NoPowerForOnePass)]
    [TestCase(Trouble.LookThrows)]
    [TestCase(Trouble.EdgeThrows)]
    public async Task AFaultInAHold_IsNotedWhileItsStopStillHangs(Trouble trouble)
    {
        int before = await HoldAsync(_rig);
        var stop = _rig.Pan.HangWrite();
        var striking = StrikeAsync(trouble);
        await stop.Reached.WaitAsync(HeadRig.Patience);
        var noted = _rig.Journal.WaitForHolds(1).Select(Told.Of).ToArray();

        stop.LetGo();
        var told = await striking;
        Assert.That(noted, Is.EqualTo(told), "while the stop hangs");

        var next = await WarmAsync(_rig, AimAxis.Tilt);
        AssertNotedSince(before, [.. told, .. next]);
    }

    /// <summary>
    /// A pass whose read hangs ends without an edge, and a stop that fails in it is still noted with that pass's own
    /// time.
    /// </summary>
    [Test]
    public async Task AStopThatFailsInAPassWhoseReadHangs_IsNotedWithThatPassesTime()
    {
        int before = await HoldAsync(_rig);
        _rig.Pan.FailWrites();
        var read = _rig.Tilt.HangRead();
        int ended = _rig.Driver.PassesEnded;

        _rig.MoveTheClock(Limits.LoopPeriod);
        await read.Reached.WaitAsync(HeadRig.Patience);
        Told[] told =
        [
            NowTold(_rig, PartReason.PositionLost, AimAxis.Tilt), NowTold(_rig, PartReason.HardwareFault, AimAxis.Pan)
        ];

        // Only the read's deadline can end that pass now.
        await _rig.PassWithAReadHungAsync(ended);
        read.LetGo();
        AssertNotedSince(before, told);
    }

    /// <summary>
    /// A loop that breaks on something nobody foresaw leaves a note that nobody knows where the head stands, once both
    /// motors were told to stop. What broke it comes out of the head's stop.
    /// </summary>
    [Test]
    public async Task ALoopThatBreaksWhileTheHeadHolds_LeavesANote()
    {
        var clock = new BrokenClock();
        await using var rig = new HeadRig(AimAngles.Home, clock: clock);
        int before = await HoldAsync(rig);
        var (panStops, tiltStops) = rig.Stops;
        rig.Switch.RunAfterEachEdge(clock.BreakOnThisThread);

        // That pass never ends, so the test moves the clock itself.
        rig.MoveTheClock(Limits.LoopPeriod);
        Told[] told = [NowTold(rig, PartReason.PositionLost)];
        AssertNotedSince(rig, before, told);
        Assert.That(rig.Stops, Is.EqualTo((panStops + 1, tiltStops + 1)));

        using var limit = new CancellationTokenSource(HeadRig.Patience);
        Assert.That(async () => await rig.Driver.StopAsync(limit.Token), Throws.InvalidOperationException);
        AssertNotedSince(rig, before, told);
    }

    /// <summary>An aim that is refused is no new turn, so the fault that refuses it isn't noted for it again.</summary>
    [Test]
    public async Task AFaultThatRefusesAims_IsNotNotedAgainForThem()
    {
        int before = await HoldAsync(_rig);
        var told = await WarmAsync(_rig, AimAxis.Pan);
        for (int aim = 0; aim < 3; aim++)
        {
            Assert.That(await _rig.ReasonOfAimAsync(0, 0), Is.EqualTo(PartReason.Overheated));
            await _rig.PassAsync(2);
        }

        var next = await WarmAsync(_rig, AimAxis.Tilt);
        AssertNotedSince(before, [.. told, .. next]);
    }

    /// <summary>
    /// What the note of a turn or of a start has told is not told again in the hold after it, for as long as it lasts.
    /// That note names the motor too.
    /// </summary>
    [Test]
    public async Task AFaultATurnOrAStartHasTold_IsNotNotedAgain([Values] bool isATurn)
    {
        if (isATurn) await _rig.StartAsync();
        var silent = _rig.PanProbe.HangRead();
        var call = isATurn ? await BeginATurnBesideARoundAsync() : await StartUntilSteadyAsync();

        if (isATurn) _rig.PanProbe.Refuse(TemperatureFault.LineDead);
        else _rig.PanProbe.Show(55);
        await _rig.AnswerAsync(silent);
        var reason = await (isATurn ? _rig.FinishTurnAsync(call) : HeadRig.ReasonOfAsync(call));
        Assert.That(reason, Is.EqualTo(isATurn ? PartReason.NoResponse : PartReason.Overheated));

        await _rig.PassAsync(100);
        var next = await WarmAsync(_rig, AimAxis.Tilt);

        _rig.Journal.WaitForHolds(1);
        var notes = _rig.Journal.Notes.Skip(isATurn ? 1 : 0).ToArray();
        Assert.That((notes[0].Reason, notes[0].Axis), Is.EqualTo((reason, (AimAxis?)AimAxis.Pan)));
        Assert.That(notes.Skip(1).Select(Told.Of), Is.EqualTo(next));
    }

    /// <summary>
    /// A turn's note names one fault. Whatever else the same pass found gets a note of its own, with that pass's time:
    /// the other motor's stall and the lockout it brings, or a probe that can't be read beside a motor too warm.
    /// </summary>
    [Test]
    public async Task WhatATurnDidntTell_StillGetsItsOwnNote([Values] bool byStalls)
    {
        await using var rig = new HeadRig(AimAngles.Home, HeadSamples.Limits(stallsToLockout: 2));
        await rig.StartAsync();
        var told = byStalls ? await StallBothInATurnAsync(rig) : await LoseBothWarmthsInATurnAsync(rig);
        var next = await LoseThePansAngleAsync(rig);

        Assert.That(rig.Journal.WaitForHolds(told.Length).Select(Told.Of), Is.EqualTo(told[1..].Concat(next)));
        var turn = rig.Journal.WaitForTurns(1).Single();
        Assert.That((turn.Reason, turn.Axis), Is.EqualTo((told[0].Reason, told[0].Axis)));
    }

    /// <summary>
    /// A first temperature that is still due isn't wrong yet. A start that ends before it, for power that never came,
    /// leaves no note of it, and neither does the hold.
    /// </summary>
    [Test]
    public async Task AFirstTemperatureStillDue_IsNeverNoted()
    {
        _rig.Switch.StickOpen();
        var silent = _rig.PanProbe.HangRead();
        Assert.That(await _rig.StartAsync(), Is.EqualTo(PartReason.HardwareFault));
        await _rig.PassAsync(5);

        await _rig.AnswerAsync(silent);
        await _rig.PassAsync(5);
        var next = await WarmAsync(_rig, AimAxis.Tilt);

        Assert.That(_rig.Journal.WaitForHolds(1).Select(Told.Of), Is.EqualTo(next));
        Assert.That(_rig.Journal.WaitForStarts(1).Single().Finding, Is.EqualTo(HeadFinding.StartPowerNeverCame));
    }

    /// <summary>
    /// Power that goes in a start costs it its position too, and its note names only the power. So the lost position is
    /// noted by itself, with the time of the first pass without power, unless the start passed after all.
    /// </summary>
    [Test]
    public async Task PowerLostInAStart_IsNotedAsALostPositionToo_UnlessTheStartPasses([Values] bool comesBack)
    {
        // The switch has passed its check by then, and the wires have only just their power back.
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.FirstPassAsync();
        await _rig.PassAsync(HeadRig.PassesUntilReadingsCount - 1);

        _rig.Switch.StickOpen();
        await _rig.PassAsync(1);
        var lost = NowTold(_rig, PartReason.PositionLost);
        if (comesBack) _rig.Switch.Mend();
        else await _rig.PassAsync(PassesToClose - 1);
        var reason = await (comesBack ? _rig.FinishAsync(start) : HeadRig.ReasonOfAsync(start));
        Assert.That(reason, Is.EqualTo(comesBack ? null : PartReason.HardwareFault));

        await _rig.PassAsync(10);
        var next = await WarmAsync(_rig, AimAxis.Tilt);
        Assert.That(_rig.Journal.WaitForHolds(comesBack ? 1 : 2).Select(Told.Of),
            Is.EqualTo(comesBack ? next : [lost, .. next]));
        Assert.That(_rig.Journal.WaitForStarts(1).Single().Finding,
            Is.EqualTo(comesBack ? HeadFinding.StartPassed : HeadFinding.StartPowerNeverCame));
    }

    /// <summary>
    /// A motor that holds a head already locked out is off its pulse, and its angle can't be read in the very pass its
    /// time is up. That is a lost position, and no stall is noted from the angle before it. One that can be read is.
    /// </summary>
    [Test]
    public async Task AStallReadFromAnOldAngle_IsNeverNoted([Values] bool canBeRead)
    {
        await using var rig = new HeadRig(AimAngles.Home, HeadSamples.Limits(stallsToLockout: 1));
        int before = await HoldAsync(rig);
        var lockout = await StallThePanOnceTooOftenAsync(rig);

        rig.Tilt.TurnByHandTo(15);
        await rig.PassAsync(HeadRig.PassesToAStall);
        if (!canBeRead) rig.Tilt.FailReads();
        await rig.PassAsync(1);
        var found = NowTold(rig, canBeRead ? PartReason.OverCurrent : PartReason.PositionLost, AimAxis.Tilt);

        var next = await WarmAsync(rig, AimAxis.Tilt);
        AssertNotedSince(rig, before, [.. lockout, found, .. next]);
    }

    /// <summary>
    /// Starts the head, lets it stall this often in a turn, and turns it to pan 10 and tilt 5, where it holds. It gives
    /// how many notes there are by then.
    /// </summary>
    private static async Task<int> HoldAsync(HeadRig rig, int stallsBefore = 0)
    {
        Assert.That(await rig.StartAsync(), Is.Null);
        for (int stall = 0; stall < stallsBefore; stall++)
        {
            rig.Pan.Freeze();
            Assert.That(await rig.TurnAsync(30, 0), Is.EqualTo(PartReason.OverCurrent));
            rig.Pan.Mend();
        }

        Assert.That(await rig.TurnAsync(10, 5), Is.Null, "the turn to where it holds");
        return rig.Journal.WaitForNotes(stallsBefore + 2).Count;
    }

    /// <summary>
    /// Holds that these faults, and no others, were noted in the hold that began after this many notes.
    /// </summary>
    private void AssertNotedSince(int before, Told[] told) => AssertNotedSince(_rig, before, told);

    /// <summary>The same for the head in this rig.</summary>
    private static void AssertNotedSince(HeadRig rig, int before, Told[] told)
    {
        rig.Journal.WaitForHolds(told.Length);
        var notes = rig.Journal.Notes.Skip(before).ToArray();
        Assert.That(notes.Select(Told.Of), Is.EqualTo(told));
        Assert.That(notes.Select(note => note.Finding), Is.All.EqualTo(HeadFinding.FaultWhileHolding));
        Assert.That(notes.Select(note => note.EndedUtc.Offset), Is.All.EqualTo(TimeSpan.Zero));
    }

    /// <summary>What a note must say of a fault that the last pass has found.</summary>
    private static Told NowTold(HeadRig rig, PartReason reason, AimAxis? axis = null) =>
        new(reason, axis, rig.Clock.GetUtcNow());

    /// <summary>
    /// Lets this go wrong with the head that holds, up to the pass that finds it, and gives what the notes must say.
    /// </summary>
    private Task<Told[]> StrikeAsync(Trouble trouble) => trouble switch
    {
        Trouble.PanUnread => LoseThePansAngleAsync(_rig),
        Trouble.Stall => StallThePanAsync(_rig),
        Trouble.StallWithItsStopHeld => StallThePanWithItsStopHeldAsync(_rig),
        Trouble.ThirdStall => StallThePanOnceTooOftenAsync(_rig),
        Trouble.TooWarm => WarmAsync(_rig, AimAxis.Pan),
        Trouble.ProbesLineDead => LoseThePansProbeAsync(_rig),
        Trouble.NoPowerForOnePass => LoseThePowerForOnePassAsync(_rig),
        Trouble.NoPowerForGood => LoseThePowerForGoodAsync(_rig),
        Trouble.LookThrows => FailOneLookAsync(_rig),
        Trouble.TooWarmAndCantBeStopped => WarmThePanThatCantBeStoppedAsync(_rig),
        Trouble.EdgeThrows => FailOneEdgeAsync(_rig),
        Trouble.ProbeHangs => SilenceAProbeAsync(_rig),
        _ => throw new ArgumentOutOfRangeException(nameof(trouble), trouble, null)
    };

    /// <summary>Mends the pan and cools it, and lets the head find itself again.</summary>
    private async Task MendAsync()
    {
        _rig.Pan.Mend();
        _rig.PanProbe.Show(25);
        await _rig.NextRoundAsync();
        await _rig.PassAsync(HeadRig.PassesFromPowerToSteady + 2);
        Assert.That(_rig.Driver.State.CheckPosition().Reason, Is.Null, "once it is mended");
    }

    /// <summary>The pan's wire can't be read any more.</summary>
    private static Task<Told[]> LoseThePansAngleAsync(HeadRig rig) => LoseTheAngleAsync(rig, AimAxis.Pan);

    /// <summary>This axis's wire can't be read any more.</summary>
    private static async Task<Told[]> LoseTheAngleAsync(HeadRig rig, AimAxis axis)
    {
        rig.MotorOf(axis).FailReads();
        await rig.PassAsync(1);
        return [NowTold(rig, PartReason.PositionLost, axis)];
    }

    /// <summary>The pan is turned off its pulse by hand, until it has stalled.</summary>
    private static async Task<Told[]> StallThePanAsync(HeadRig rig)
    {
        rig.Pan.TurnByHandTo(20);
        await rig.PassAsync(HeadRig.PassesToAStall + 1);
        return [NowTold(rig, PartReason.OverCurrent, AimAxis.Pan)];
    }

    /// <summary>The same, and that was one stall too many.</summary>
    private static async Task<Told[]> StallThePanOnceTooOftenAsync(HeadRig rig) =>
        [.. await StallThePanAsync(rig), NowTold(rig, PartReason.ProtectionLockout)];

    /// <summary>
    /// The same single stall, but its stop takes a second. By then the switch may have opened, so nobody knows where
    /// the head stands, and the pass that finds both began before that second.
    /// </summary>
    private static async Task<Told[]> StallThePanWithItsStopHeldAsync(HeadRig rig)
    {
        rig.Pan.TurnByHandTo(20);
        await rig.PassAsync(HeadRig.PassesToAStall);
        var stop = rig.Pan.HangWrite();
        int ended = rig.Driver.PassesEnded;
        rig.MoveTheClock(Limits.LoopPeriod);
        await stop.Reached.WaitAsync(HeadRig.Patience);
        Told[] told = [NowTold(rig, PartReason.OverCurrent, AimAxis.Pan), NowTold(rig, PartReason.PositionLost)];

        rig.MoveTheClock(TimeSpan.FromSeconds(1));
        stop.LetGo();

        // That pass, and the one that came due meanwhile.
        Assert.That(() => rig.Driver.PassesEnded,
            Is.EqualTo(ended + 2).After(HeadRig.Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);
        return told;
    }

    /// <summary>This motor's probe says 55 degrees.</summary>
    private static Task<Told[]> WarmAsync(HeadRig rig, AimAxis axis) =>
        ProbeAsync(rig, axis, () => rig.ProbeOf(axis).Show(55), PartReason.Overheated);

    /// <summary>The pan's probe says that its line is dead.</summary>
    private static Task<Told[]> LoseThePansProbeAsync(HeadRig rig) =>
        ProbeAsync(rig, AimAxis.Pan, () => rig.PanProbe.Refuse(TemperatureFault.LineDead), PartReason.NoResponse);

    /// <summary>
    /// Lets this probe give another answer between two passes, so the pass that finds it is sure.
    /// </summary>
    private static async Task<Told[]> ProbeAsync(HeadRig rig, AimAxis axis, Action change, PartReason reason)
    {
        var asked = rig.ProbeOf(axis).HangRead();
        await rig.NextRoundAsync();
        change();
        await rig.AnswerAsync(asked);
        return [NowTold(rig, reason, axis)];
    }

    /// <summary>The pan is too warm, and can't be stopped in the pass that finds it, but can in the next.</summary>
    private static async Task<Told[]> WarmThePanThatCantBeStoppedAsync(HeadRig rig)
    {
        rig.Pan.FailWrites();
        var warm = await WarmAsync(rig, AimAxis.Pan);
        rig.Pan.Mend();
        return [.. warm, NowTold(rig, PartReason.HardwareFault, AimAxis.Pan)];
    }

    /// <summary>One pass finds the motors without power, and it is back by the next.</summary>
    private static async Task<Told[]> LoseThePowerForOnePassAsync(HeadRig rig)
    {
        rig.Switch.StickOpen();
        await rig.PassAsync(1);
        rig.Switch.Mend();
        return [NowTold(rig, PartReason.PositionLost)];
    }

    /// <summary>The power goes, and stays away for longer than the switch may take to close.</summary>
    private static async Task<Told[]> LoseThePowerForGoodAsync(HeadRig rig)
    {
        rig.Switch.StickOpen();
        await rig.PassAsync(1);
        var lost = NowTold(rig, PartReason.PositionLost);
        await rig.PassAsync(PassesToClose - 1);
        return [lost, NowTold(rig, PartReason.HardwareFault)];
    }

    /// <summary>One look at the motors' power throws.</summary>
    private static async Task<Told[]> FailOneLookAsync(HeadRig rig)
    {
        rig.Switch.FailTheNextLook();
        await rig.PassAsync(1);
        return [NowTold(rig, PartReason.HardwareFault)];
    }

    /// <summary>One edge can't be made.</summary>
    private static async Task<Told[]> FailOneEdgeAsync(HeadRig rig)
    {
        rig.Switch.FailTheNextEdge();
        await rig.PassAsync(1);
        return [NowTold(rig, PartReason.HardwareFault)];
    }

    /// <summary>The pan's probe hangs for good, until the last round is too old to count.</summary>
    private static async Task<Told[]> SilenceAProbeAsync(HeadRig rig)
    {
        // One pass has gone by since the last good round began.
        await rig.NextRoundAsync();
        rig.PanProbe.HangRead();
        await rig.PassAsync(HeadRig.PassesToTheStaleAge);
        return [NowTold(rig, PartReason.NoResponse)];
    }

    /// <summary>Begins a turn while a round of temperatures waits for the pan's probe.</summary>
    private async Task<Task> BeginATurnBesideARoundAsync()
    {
        await _rig.NextRoundAsync();
        return await _rig.BeginATurnAsync();
    }

    /// <summary>Begins a start, and gives it once the head stands steady and only a probe is missing.</summary>
    private async Task<Task> StartUntilSteadyAsync()
    {
        var start = _rig.Driver.QualifyAsync(CancellationToken.None);
        await _rig.PassUntilReadingsCountAsync();
        await _rig.PassAsync(HeadRig.PassesToSettle + 1);
        return start;
    }

    /// <summary>
    /// Freezes both motors in a turn, on a head that two stalls lock out. It gives what the turn's note must say, and
    /// after that what the others must.
    /// </summary>
    private static async Task<Told[]> StallBothInATurnAsync(HeadRig rig)
    {
        rig.Pan.Freeze();
        rig.Tilt.Freeze();
        var turn = await rig.BeginATurnAsync();
        await rig.PassAsync(HeadRig.PassesToAStall + 1);
        Told[] told =
        [
            NowTold(rig, PartReason.OverCurrent, AimAxis.Pan), NowTold(rig, PartReason.OverCurrent, AimAxis.Tilt),
            NowTold(rig, PartReason.ProtectionLockout)
        ];

        Assert.That(await rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.OverCurrent));
        return told;
    }

    /// <summary>
    /// Lets one round say, in the middle of a turn, that the pan's line is dead and the tilt too warm. It gives what
    /// the turn's note must say, and after that what the other must.
    /// </summary>
    private static async Task<Told[]> LoseBothWarmthsInATurnAsync(HeadRig rig)
    {
        var asked = rig.PanProbe.HangRead();
        await rig.NextRoundAsync();
        rig.PanProbe.Refuse(TemperatureFault.LineDead);
        rig.TiltProbe.Show(55);
        var turn = await rig.BeginATurnAsync();
        await rig.AnswerAsync(asked);
        Told[] told =
            [NowTold(rig, PartReason.Overheated, AimAxis.Tilt), NowTold(rig, PartReason.NoResponse, AimAxis.Pan)];

        Assert.That(await rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.Overheated));
        return told;
    }

    /// <summary>What a note says of one fault: the reason, the motor whose fault alone it is, and when.</summary>
    private sealed record Told(PartReason? Reason, AimAxis? Axis, DateTimeOffset At)
    {
        /// <summary>What this note says.</summary>
        public static Told Of(HeadNote note) => new(note.Reason, note.Axis, note.EndedUtc);
    }
}
