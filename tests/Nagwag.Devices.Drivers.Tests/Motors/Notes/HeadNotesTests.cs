using LouisAgent.Choices;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors.Notes;

/// <summary>
/// Each turn of the head leaves one note of how it ended, and a journal that goes wrong changes nothing the head does.
/// </summary>
public sealed class HeadNotesTests
{
    private CancellationTokenSource _givingUp = null!;
    private HeadRig _rig = null!;
    private HungCall? _hung;

    /// <summary>
    /// A head at rest, facing home, on a board two hours ahead of UTC, and a caller who may give up.
    /// </summary>
    [SetUp]
    public void FitTheHead()
    {
        // Ahead of UTC, or a note written in local time would pass for one in UTC.
        var clock = new FakeTimeProvider();
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("ahead", TimeSpan.FromHours(2), null, null));

        _givingUp = new CancellationTokenSource();
        _rig = new HeadRig(AimAngles.Home, clock: clock);
        _hung = null;
    }

    /// <summary>Lets go of a call that still hangs, of the head and of its caller.</summary>
    [TearDown]
    public async Task LetTheHeadGo()
    {
        _hung?.LetGo();
        await _rig.DisposeAsync();
        _givingUp.Dispose();
    }

    /// <summary>
    /// However a turn ends, it leaves one note, with a code of that ending's own, the reason its caller hears and a
    /// time in UTC. Every code of a turn is tried.
    /// </summary>
    [TestCaseSource(nameof(TurnEndings))]
    public async Task EachMove_WritesOneNote(HeadFinding ending)
    {
        await _rig.StartAsync();
        Assert.That(_rig.Journal.Turns, Is.Empty, "before any turn");

        var takenUtc = _rig.Clock.GetUtcNow() + HeadLimits.Provisional.LoopPeriod;
        var turn = await PlayAsync(ending);
        await EndAsync(turn, ending);

        var written = _rig.Journal.WaitForTurns(1).Single();
        Assert.That(written.Finding, Is.EqualTo(ending));
        Assert.That(written.Asked, Is.EqualTo(new AimAngles(30, 10)));
        Assert.That(written.Reason, Is.EqualTo((turn.Exception?.InnerException as PartFailedException)?.Reason));

        // From the pass that took it, since the clock may have moved on by a pass once the call has ended.
        Assert.That(written.EndedUtc - written.Took, Is.EqualTo(takenUtc));
        Assert.That(written.EndedUtc.Offset, Is.EqualTo(TimeSpan.Zero));
    }

    /// <summary>
    /// The note of a turn says what was asked, how long the turn took from the pass that took it, and for each motor
    /// where it stood still and how often it was trimmed.
    /// </summary>
    [Test]
    public async Task ALandedMovesNote_SaysWhereEachMotorSettled_AndWhatItTook()
    {
        await _rig.StartAsync();
        _rig.Pan.LandOffBy(-0.8);

        Assert.That(await _rig.TurnAsync(30, 10), Is.Null);

        // Two passes to turn and four to stand still, then one to follow its trim and four to stand still again.
        var note = _rig.Journal.WaitForTurns(1).Single();
        Assert.That(note.Took, Is.EqualTo(TimeSpan.FromMilliseconds(550)));
        Assert.That(note.Pan.SettledVolts, Is.EqualTo(2.2).Within(0.001));
        Assert.That(note.Pan.SettledDegrees, Is.EqualTo(30).Within(0.001));
        Assert.That(note.Pan.Trims, Is.EqualTo(1));
        Assert.That(note.Tilt.SettledVolts, Is.EqualTo(1.833).Within(0.001));
        Assert.That(note.Tilt.SettledDegrees, Is.EqualTo(10).Within(0.001));
        Assert.That(note.Tilt.Trims, Is.Zero);
    }

    /// <summary>
    /// A turn that ends with the position lost says no angle, since nobody knows one, and the trims it had. A turn
    /// after it counts its own trims from none.
    /// </summary>
    [Test]
    public async Task ALostMovesNote_SaysNoAngle_AndTheNextCountsItsOwnTrims()
    {
        await _rig.StartAsync();
        _rig.Pan.LandOffBy(-0.8);
        var turn = _rig.AimAsync(30, 10);
        await _rig.PassUntilSentAsync((3, 2));
        _rig.Tilt.FailReads();

        Assert.That(await _rig.FinishTurnAsync(turn), Is.EqualTo(PartReason.PositionLost));
        var lost = _rig.Journal.WaitForTurns(1).Single();
        Assert.That(lost.Pan, Is.EqualTo(new HeadNote.Motor(null, null, 1)));
        Assert.That(lost.Tilt, Is.EqualTo(new HeadNote.Motor(null, null, 0)));

        foreach (var servo in new[] { _rig.Pan, _rig.Tilt }) servo.Mend();
        await _rig.PassAsync(HeadRig.PassesToSettle + 2);
        _rig.WaitForReason(null);
        Assert.That(await _rig.TurnAsync(0, 0), Is.Null);
        Assert.That(_rig.Journal.WaitForTurns(2)[1].Pan.Trims, Is.Zero);
    }

    /// <summary>
    /// An aim that never got its turn leaves no note: one past the reach, and one given up on while it waited.
    /// </summary>
    [Test]
    public async Task AnAimThatNeverGotItsTurn_LeavesNoNote()
    {
        await _rig.StartAsync();
        Assert.That(() => _rig.AimAsync(36, 0), Throws.InstanceOf<ArgumentOutOfRangeException>());

        var first = _rig.AimAsync(30, 10);
        var waiting = _rig.AimAsync(-30, -10, _givingUp.Token);
        await _givingUp.CancelAsync();
        Assert.That(() => waiting.WaitAsync(HeadRig.Patience), Throws.InstanceOf<OperationCanceledException>());

        Assert.That(await _rig.FinishTurnAsync(first), Is.Null);
        var note = _rig.Journal.WaitForTurns(1).Single();
        Assert.That(note.Asked, Is.EqualTo(new AimAngles(30, 10)));
    }

    /// <summary>
    /// With a journal that throws at every note, a turn that lands, one given up on and one whose pulse can't be sent
    /// each end as they do with one that works.
    /// </summary>
    [Test]
    public async Task AJournalThatThrows_ChangesNothingTheHeadDoes()
    {
        await using var other = new HeadRig(AimAngles.Home);
        other.Journal.Break();

        var working = await PlayThreeTurnsAsync(_rig);
        var throwing = await PlayThreeTurnsAsync(other);

        Assert.That(throwing, Is.EqualTo(working));
        Assert.That(other.Journal.WaitForTurns(5), Has.Count.EqualTo(5), "what the journal was sent");
    }

    /// <summary>
    /// A journal that throws at the note of a fault found in a hold is still handed the next one.
    /// </summary>
    [Test]
    public async Task AJournalThatThrows_IsHandedTheNextNote_OfAFaultInAHold()
    {
        _rig.Journal.Break();
        await _rig.StartAsync();
        Assert.That(await _rig.TurnAsync(0, 0), Is.Null);
        _rig.Journal.WaitForNotes(2);

        _rig.Pan.TurnByHandTo(10);
        await _rig.PassAsync(HeadRig.PassesToAStall + 1);
        var stall = _rig.Journal.WaitForNotes(3)[2];
        _rig.TiltProbe.Show(55);
        await _rig.NextRoundAsync();
        var warm = _rig.Journal.WaitForNotes(4)[3];

        Assert.That((stall.Reason, stall.Axis), Is.EqualTo((PartReason.OverCurrent, AimAxis.Pan)));
        Assert.That((warm.Reason, warm.Axis), Is.EqualTo((PartReason.Overheated, AimAxis.Tilt)));
    }

    /// <summary>
    /// While a journal hangs on the note of one turn, that turn's call has ended all the same, and the next aim lands.
    /// Its note comes once the journal goes on.
    /// </summary>
    [Test]
    public async Task ASlowJournal_HoldsUpNoOtherTurn()
    {
        await _rig.StartAsync();
        _rig.Journal.WaitForStarts(1);
        using var held = _rig.Journal.HoldTheNext();

        Assert.That(await _rig.TurnAsync(30, 10), Is.Null, "with its note held");
        Assert.That(await _rig.TurnAsync(-30, -10), Is.Null, "the next aim");
        Assert.That(_rig.Driver.Aim, Is.EqualTo(new AimAngles(-30, -10)));
        Assert.That(_rig.Journal.WaitForTurns(1), Has.Count.EqualTo(1), "with the journal still busy");

        held.Set();
        Assert.That(_rig.Journal.WaitForTurns(2).Select(note => note.Asked),
            Is.EqualTo(new[] { new AimAngles(30, 10), new AimAngles(-30, -10) }));
    }

    /// <summary>
    /// A stall in a turn is noted even when the stop it leads to never comes back. It stands behind the note of the
    /// turn that got no answer, with the time of the pass that found it, and what follows from the hang is no news.
    /// </summary>
    [Test]
    public async Task AStallWhoseStopHangs_IsNotedOnceItsCallerIsTold()
    {
        await _rig.StartAsync();
        _rig.Pan.Freeze();
        var turn = await _rig.BeginATurnAsync();
        await _rig.PassAsync(HeadRig.PassesToAStall);
        int ended = _rig.Driver.PassesEnded;

        var foundUtc = await HangAPassAsync();
        Assert.That(await HeadRig.ReasonOfAsync(turn), Is.EqualTo(PartReason.PositionLost));
        var noted = _rig.Journal.WaitForNotes(3);
        Assert.That(noted[1].Finding, Is.EqualTo(HeadFinding.TurnUnanswered), "while the stop hangs");
        Assert.That((noted[2].Reason, noted[2].Axis, noted[2].EndedUtc),
            Is.EqualTo((PartReason.OverCurrent, AimAxis.Pan, foundUtc)), "while the stop hangs");

        await AssertAWarmTiltIsTheNextNoteAsync(3, ended);
    }

    /// <summary>
    /// A turn whose pulse never comes back, with nothing else wrong, leaves its own note alone. The lost position that
    /// one tells isn't noted again.
    /// </summary>
    [Test]
    public async Task AnUnansweredTurn_WithNothingElseWrong_LeavesOneNote()
    {
        await _rig.StartAsync();
        int ended = _rig.Driver.PassesEnded;
        var turn = _rig.AimAsync(30, 10);

        await HangAPassAsync();
        Assert.That(await HeadRig.ReasonOfAsync(turn), Is.EqualTo(PartReason.PositionLost));
        Assert.That(_rig.Journal.WaitForNotes(2)[1].Finding, Is.EqualTo(HeadFinding.TurnUnanswered));

        await AssertAWarmTiltIsTheNextNoteAsync(2, ended);
    }

    /// <summary>
    /// A stall is noted too when the head is stopped straight after it, before the other motor stands still. The turn's
    /// own note says only that the head was stopped.
    /// </summary>
    [Test]
    public async Task AStallInATurnThatTheHeadsStopEnds_IsStillNoted()
    {
        await _rig.StartAsync();
        _rig.Pan.Freeze();
        var turn = await _rig.BeginATurnAsync();
        await _rig.PassAsync(HeadRig.PassesToAStall + 1);
        var foundUtc = _rig.Clock.GetUtcNow();
        Assert.That(_rig.Pulses.Pan, Is.EqualTo(PulseState.Off), "that pass found the stall");
        await HeadRig.StaysOpenAsync(turn, "the tilt doesn't stand still yet");

        await _rig.Driver.StopAsync(CancellationToken.None).WaitAsync(HeadRig.Patience);
        Assert.That(() => turn.WaitAsync(HeadRig.Patience), Throws.InstanceOf<OperationCanceledException>());

        var noted = _rig.Journal.WaitForNotes(3);
        Assert.That(noted[1].Finding, Is.EqualTo(HeadFinding.TurnStopped));
        Assert.That((noted[2].Reason, noted[2].Axis, noted[2].EndedUtc),
            Is.EqualTo((PartReason.OverCurrent, AimAxis.Pan, foundUtc)));
    }

    /// <summary>Each way a turn can end, which its code's first word tells from a start's.</summary>
    private static IEnumerable<HeadFinding> TurnEndings() =>
        Enum.GetValues<HeadFinding>().Where(ending => ending.Wire().StartsWith("turn_", StringComparison.Ordinal));

    /// <summary>Turns the head to 30 and 10 and makes that turn end this way, all but its last passes.</summary>
    private async Task<Task> PlayAsync(HeadFinding ending)
    {
        if (ending is HeadFinding.TurnMissed) _rig.Pan.JamAt(28.4);
        if (ending is HeadFinding.TurnStalled) _rig.Pan.Freeze();
        if (ending is HeadFinding.TurnUnanswered) _hung = _rig.Pan.HangWrite();

        var turn = _rig.AimAsync(30, 10, _givingUp.Token);
        if (ending is HeadFinding.TurnLockedOut)
        {
            // Found as the turn begins, so no pulse is sent for it.
            _rig.Driver.State.LockOut();
            return turn;
        }

        if (ending is HeadFinding.TurnUnanswered)
        {
            _rig.MoveTheClock(TimeSpan.FromMilliseconds(50));
            await Task.WhenAny(_hung!.Reached, Task.Delay(HeadRig.Patience));
            _rig.MoveTheClock(TimeSpan.FromSeconds(5));
            return turn;
        }

        await _rig.PassAsync(1);
        _rig.WaitForWrites((2, 2));
        await (ending switch
        {
            HeadFinding.TurnGivenUp => _givingUp.CancelAsync(),
            HeadFinding.TurnStopped => _rig.Driver.StopAsync(CancellationToken.None),
            _ => Task.CompletedTask
        });
        if (ending is HeadFinding.TurnLostThePosition) _rig.Pan.FailReads();
        if (ending is HeadFinding.TurnOutOfTime)
        {
            // It never stands still for the turn's whole time, and does once it is held.
            _rig.Pan.Wander(2);
            await _rig.PassAsync(HeadRig.PassesToTheMoveBound);
            _rig.WaitForWrites((3, 3));
            _rig.Pan.Mend();
        }

        if (ending is HeadFinding.TurnTooWarm or HeadFinding.TurnWarmthUnknown)
        {
            if (ending is HeadFinding.TurnTooWarm) _rig.PanProbe.Show(55);
            else _rig.PanProbe.Refuse(TemperatureFault.LineDead);

            // It never stands still until its motors' temperatures are read again, and does once it is held.
            _rig.Tilt.Wander(2);
            await _rig.NextRoundAsync();
            _rig.Tilt.Mend();
        }

        if (ending is HeadFinding.TurnFaulted)
        {
            _rig.Pan.FailPulses();
            await _givingUp.CancelAsync();
        }

        return turn;
    }

    /// <summary>Lets passes go by until this turn has ended, however it does.</summary>
    private async Task EndAsync(Task turn, HeadFinding ending)
    {
        // A loop that has stopped, or whose motor hangs, ends no pass any more. The call ends without one.
        int passes = ending is HeadFinding.TurnStopped or HeadFinding.TurnUnanswered
            ? 0
            : HeadRig.PassesToTheMoveBound + HeadRig.PassesToTheBound;
        for (int pass = 0; pass < passes && !turn.IsCompleted; pass++) await _rig.PassAsync(1);

        await Task.WhenAny(turn, Task.Delay(HeadRig.Patience));
        Assert.That(turn.IsCompleted, Is.True, "The turn never ended.");
    }

    /// <summary>
    /// Lets the next pass hang in what it tells the pan, for longer than a caller waits, and gives the time that pass
    /// began.
    /// </summary>
    private async Task<DateTimeOffset> HangAPassAsync()
    {
        _hung = _rig.Pan.HangWrite();
        _rig.MoveTheClock(HeadLimits.Provisional.LoopPeriod);
        await _hung.Reached.WaitAsync(HeadRig.Patience);
        var beganUtc = _rig.Clock.GetUtcNow();
        _rig.MoveTheClock(HeadLimits.Provisional.LongestCall);

        return beganUtc;
    }

    /// <summary>
    /// Lets the pass go that hung after this many had ended, and holds that a tilt too warm is the very next note after
    /// these.
    /// </summary>
    private async Task AssertAWarmTiltIsTheNextNoteAsync(int notes, int ended)
    {
        // That pass, and the one that came due meanwhile.
        _hung!.LetGo();
        Assert.That(() => _rig.Driver.PassesEnded,
            Is.EqualTo(ended + 2).After(HeadRig.Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);

        // Twice, since a round that came due in the hang may only end now.
        _rig.TiltProbe.Show(55);
        await _rig.NextRoundAsync();
        await _rig.NextRoundAsync();

        var next = _rig.Journal.WaitForNotes(notes + 1)[notes];
        Assert.That((next.Reason, next.Axis), Is.EqualTo((PartReason.Overheated, AimAxis.Tilt)), "the next note");
    }

    /// <summary>
    /// Plays a turn that lands, one given up on, a landing after each, and one whose pulse can't be sent, and says all
    /// a caller could see of them.
    /// </summary>
    private static async Task<string[]> PlayThreeTurnsAsync(HeadRig rig)
    {
        await rig.StartAsync();
        string landed = await SeenAsync(rig, rig.AimAsync(30, 10));
        string next = await SeenAsync(rig, rig.AimAsync(0, 0));

        using var givingUp = new CancellationTokenSource();
        var turn = rig.AimAsync(30, 10, givingUp.Token);
        await rig.PassAsync(1);
        rig.WaitForWrites((4, 4));
        await givingUp.CancelAsync();
        string givenUp = await SeenAsync(rig, turn);
        string afterIt = await SeenAsync(rig, rig.AimAsync(0, 0));

        rig.Pan.FailPulses();
        string failed = await SeenAsync(rig, rig.AimAsync(-30, -10));

        return [landed, next, givenUp, afterIt, failed];
    }

    /// <summary>What a caller sees of this turn once it has ended, and how it left the head and its motors.</summary>
    private static async Task<string> SeenAsync(HeadRig rig, Task turn)
    {
        string end;
        try
        {
            end = $"{await rig.FinishTurnAsync(turn)}";
        }
        catch (OperationCanceledException)
        {
            end = "cancelled";
        }

        return $"{end}, {rig.Driver.Aim}, {rig.Driver.State.CheckPosition()}, {rig.Pulses}, " +
               $"{string.Join(' ', HeadRig.Microseconds(rig.Pan))}, {string.Join(' ', HeadRig.Microseconds(rig.Tilt))}";
    }
}
