using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Watch;

/// <summary>
/// The heat watch goes round every 10 seconds, whatever happens to what it reads. A read that is stuck costs only its
/// own answer, and when the last round ended tells a watch that goes on from one that doesn't.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HeatWatchTests
{
    /// <summary>How many rounds begin in an hour.</summary>
    private const int RoundsInAnHour = 360;

    private WatchBench _bench = null!;

    /// <summary>A watch that hasn't started.</summary>
    [SetUp]
    public void FitTheWatch() => _bench = new WatchBench();

    /// <summary>Lets go of what still hangs, and ends the watch.</summary>
    [TearDown]
    public Task EndTheWatchAsync() => _bench.EndAsync();

    /// <summary>
    /// Both are read at the start and then every 10 seconds, not sooner. A round that took its time doesn't put off
    /// the next one.
    /// </summary>
    [Test]
    public async Task BothAreRead_AtTheStart_AndThenEveryTenSeconds()
    {
        await _bench.StartAsync();
        Assert.That(StartedReads(), Is.EqualTo((1, 1)), "at the start");

        var slow = _bench.HangThePower();
        _bench.Clock.Advance(WatchBench.Round - WatchBench.OneTick);
        _bench.Clock.Advance(WatchBench.OneTick);
        await WatchBench.ReachAsync(slow);
        _bench.Clock.Advance(TimeSpan.FromSeconds(1.9));
        slow.LetGo();
        await _bench.AssertRoundEndedAsync();
        Assert.That(StartedReads(), Is.EqualTo((2, 2)), "at 10 s");

        await _bench.RunRoundAsync();
        Assert.That(StartedReads(), Is.EqualTo((3, 3)), "at 20 s");
        Assert.That(_bench.LastRoundEnded, Is.EqualTo(TimeSpan.FromSeconds(20)));
    }

    /// <summary>
    /// One read of the Pi's chip is stuck for an hour. The rounds go on ending and look at the camera's power, no
    /// second read begins beside it, and the camera is slowed once the last number is too old.
    /// </summary>
    [Test]
    public async Task AReadOfThePiStuckForAnHour_CostsOnlyThePisNumber()
    {
        await _bench.StartAsync();
        var stuck = await _bench.RunRoundWithTheReadStuckAsync();
        Assert.That(_bench.Heat.JudgeNow(), Is.EqualTo(HeatStage.Normal), "by the number from before");

        for (var round = 1; round < RoundsInAnHour; round++) await _bench.RunRoundAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_bench.LastRoundEnded, Is.EqualTo(TimeSpan.FromHours(1)), "when the last round ended");
            Assert.That(_bench.Pi.StartedReads, Is.EqualTo(2), "reads of the Pi's chip");
            Assert.That(_bench.Looks, Has.Length.EqualTo(1 + RoundsInAnHour), "looks at the camera's power");
            Assert.That(_bench.Heat.JudgeNow(), Is.Null, "what the camera may do");
        });

        stuck.LetGo();
        await WatchBench.AssertBecomesAsync(() => _bench.Pi.AnsweredReads == 2, "the read never came back");

        // The thermometer counts its answer a moment before the read itself has ended, so the first round may still
        // find that one out. The first round that finds it ended begins a new one.
        await _bench.RunRoundAsync();
        if (_bench.Pi.StartedReads == 2) await _bench.RunRoundAsync();
        Assert.That(_bench.Pi.StartedReads, Is.EqualTo(3), "once it has come back");
    }

    /// <summary>
    /// One read of the camera's power is stuck for an hour. The rounds go on ending and read the Pi's chip, so the
    /// camera may do everything, and only its rest isn't known until the read has come back.
    /// </summary>
    [Test]
    public async Task AReadOfThePowerStuckForAnHour_CostsOnlyTheRest()
    {
        // As if a round had ended just before, since a cool Pi counts for nothing while nobody has gone round yet.
        _bench.Heat.HearOfARoundsEnd();
        var stuck = _bench.HangThePower();
        _bench.Watch.Start(_bench.TakeLook);
        await WatchBench.ReachAsync(stuck);
        await WatchBench.AssertBecomesAsync(() => _bench.Heat.JudgeNow() is HeatStage.Normal, "the Pi was never read");
        _bench.Clock.Advance(HeatLimits.PowerReadDeadline);
        await _bench.AssertRoundEndedAsync();

        for (var round = 1; round <= RoundsInAnHour; round++) await _bench.RunRoundAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_bench.LastRoundEnded, Is.EqualTo(TimeSpan.FromHours(1)), "when the last round ended");
            Assert.That(StartedReads(), Is.EqualTo((1 + RoundsInAnHour, 1)), "reads of each");
            Assert.That(_bench.Looks, Is.All.EqualTo(CameraPowerStatus.NotKnown));
            Assert.That(_bench.Heat.JudgeNow(), Is.EqualTo(HeatStage.Normal), "what the camera may do");
            Assert.That(_bench.Heat.RestNow(), Is.Null, "how long it has rested");
        });
    }

    /// <summary>
    /// The watch itself is stuck, in whoever takes its looks. When its last round ended moves no further, though time
    /// goes on, and moves again once the watch does.
    /// </summary>
    [Test]
    public async Task AWatchThatIsStuck_FinishesNoRound()
    {
        await _bench.StartAsync();
        var held = _bench.HoldLooks();

        // Whoever is held may hold the thread that moves the clock, so that one isn't the test's.
        var moving = Task.Run(_bench.MoveToTheNextRound);
        await WatchBench.AssertBecomesAsync(() => held.IsCompleted, "no look came");
        _bench.Clock.Advance(TimeSpan.FromHours(1));
        Assert.That(_bench.LastRoundEnded, Is.EqualTo(TimeSpan.Zero), "while it is stuck");

        _bench.LetTheLookGo();
        await _bench.AssertRoundEndedAsync();
        await CameraBench.OutcomeOfAsync(moving);
    }

    /// <summary>
    /// The camera's power says that it is off, after 1.9 seconds. A photo that ended meanwhile has just warmed it, so
    /// no rest begins with that look, but with the one of the next round.
    /// </summary>
    [Test]
    public async Task APhotoDuringASlowLook_LeavesNoRest([Values] bool beganBeforeTheLook)
    {
        if (beganBeforeTheLook) _bench.Heat.BeginProgram();
        var slow = _bench.HangThePower();
        _bench.Watch.Start(_bench.TakeLook);
        await WatchBench.ReachAsync(slow);

        if (!beganBeforeTheLook) _bench.Heat.BeginProgram();
        _bench.Clock.Advance(TimeSpan.FromSeconds(1.9));
        _bench.Heat.EndProgram();
        slow.LetGo();
        await _bench.AssertRoundEndedAsync();
        Assert.That(_bench.Looks, Is.EqualTo(new[] { CameraPowerStatus.Off }));
        Assert.That(_bench.Heat.RestNow(), Is.Null, "after the look the photo came in between of");

        await _bench.RunRoundAsync();
        Assert.That(_bench.Heat.RestNow(), Is.EqualTo(TimeSpan.Zero), "after the next one");
    }

    /// <summary>
    /// Each look goes to whoever started the watch, one that found nothing out too. The watch tells the camera's heat
    /// of none itself, since it can't know what else is at the camera.
    /// </summary>
    [Test]
    public async Task EveryLook_GoesToWhoeverStartedTheWatch_AndToNobodyElse()
    {
        _bench.TellsTheHeat = false;
        _bench.Power.Show(CameraPowerStatus.On);
        await _bench.StartAsync();
        _bench.Power.FailReads();
        await _bench.RunRoundAsync();
        _bench.Power.Show(CameraPowerStatus.Off);
        await _bench.RunRoundAsync();

        CameraPowerStatus[] found = [CameraPowerStatus.On, CameraPowerStatus.NotKnown, CameraPowerStatus.Off];
        Assert.That(_bench.Looks, Is.EqualTo(found));
        Assert.That(_bench.Heat.RestNow(), Is.Null, "what the heat heard of them");
    }

    /// <summary>
    /// Whoever takes the looks throws. The rounds go on ending, and the camera no longer counts as resting, since
    /// nobody knows what came of that look.
    /// </summary>
    [Test]
    public async Task ALookThatFailsWithItsTaker_EndsTheRest_AndTheRoundsGoOn()
    {
        await _bench.StartAsync();
        Assert.That(_bench.Heat.RestNow(), Is.EqualTo(TimeSpan.Zero), "after the first look");

        _bench.FailsLooks = true;
        await _bench.RunRoundAsync();
        await _bench.RunRoundAsync();
        Assert.That(_bench.Heat.RestNow(), Is.Null, "after two that failed");

        _bench.FailsLooks = false;
        await _bench.RunRoundAsync();
        Assert.That(_bench.Heat.RestNow(), Is.EqualTo(TimeSpan.Zero), "after the next one");
    }

    /// <summary>How many reads were asked for, of the Pi's chip and of the camera's power.</summary>
    private (int Pi, int Power) StartedReads() => (_bench.Pi.StartedReads, _bench.Power.StartedReads);
}
