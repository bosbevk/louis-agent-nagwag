using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Watch;

/// <summary>
/// Whoever waits for the heat watch's first round goes on once that round has ended, after 2 seconds at most, or as
/// soon as it is told to give up, and none of the three is a failure.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class FirstRoundTests
{
    private WatchBench _bench = null!;

    /// <summary>A watch that hasn't started.</summary>
    [SetUp]
    public void FitTheWatch() => _bench = new WatchBench();

    /// <summary>Lets go of what still hangs, and ends the watch.</summary>
    [TearDown]
    public Task EndTheWatchAsync() => _bench.EndAsync();

    /// <summary>
    /// The round has begun, and one of its reads is slow. The wait goes on until that round is over, and then ends with
    /// no time passing.
    /// </summary>
    [Test]
    public async Task TheWait_EndsWithTheRoundsEnd_AndNotWithItsBeginning()
    {
        var slow = _bench.HangThePower();
        _bench.Watch.Start(_bench.TakeLook);
        var waiting = _bench.Watch.WaitForTheFirstRoundAsync(CancellationToken.None);
        await WatchBench.ReachAsync(slow);
        Assert.That(await CameraBench.IsStillWaitingAsync(waiting), Is.True, "while the round is under way");

        slow.LetGo();

        Assert.That(await CameraBench.OutcomeOfAsync(waiting), Is.Null);
        Assert.That(_bench.LastRoundEnded, Is.EqualTo(TimeSpan.Zero), "when the round ended");
    }

    /// <summary>
    /// The watch is stuck in whoever takes its looks, so no deadline of a read ends its round. The wait is over after 2
    /// seconds and not a moment sooner, and the round isn't.
    /// </summary>
    [Test]
    public async Task ARoundThatNeverEnds_IsWaitedForTwoSeconds()
    {
        var held = _bench.HoldLooks();
        _bench.Watch.Start(_bench.TakeLook);
        var waiting = _bench.Watch.WaitForTheFirstRoundAsync(CancellationToken.None);
        await WatchBench.AssertBecomesAsync(() => held.IsCompleted, "no look came");

        _bench.Clock.Advance(HeatLimits.FirstRoundDeadline - WatchBench.OneTick);
        Assert.That(await CameraBench.IsStillWaitingAsync(waiting), Is.True, "just before its 2 seconds are over");
        _bench.Clock.Advance(WatchBench.OneTick);

        Assert.That(await CameraBench.OutcomeOfAsync(waiting), Is.Null);
        Assert.That(_bench.LastRoundEnded, Is.Null, "when the round ended");
    }

    /// <summary>
    /// Whoever waits is told to give up while the round is stuck. The wait ends with no time passing, and throws
    /// nothing.
    /// </summary>
    [Test]
    public async Task AWaitThatIsCancelled_EndsAtOnce()
    {
        using var giveUp = new CancellationTokenSource();
        var held = _bench.HoldLooks();
        _bench.Watch.Start(_bench.TakeLook);
        var waiting = _bench.Watch.WaitForTheFirstRoundAsync(giveUp.Token);
        await WatchBench.AssertBecomesAsync(() => held.IsCompleted, "no look came");
        Assert.That(await CameraBench.IsStillWaitingAsync(waiting), Is.True, "before it is told to give up");

        await giveUp.CancelAsync();

        Assert.That(await CameraBench.OutcomeOfAsync(waiting), Is.Null);
    }

    /// <summary>The first round is over and a later one is stuck. Whoever comes to wait then doesn't.</summary>
    [Test]
    public async Task AfterTheFirstRound_NobodyWaits()
    {
        await _bench.StartAsync();
        var held = _bench.HoldLooks();

        // Whoever is held may hold the thread that moves the clock, so that one isn't the test's.
        var moving = Task.Run(_bench.MoveToTheNextRound);
        await WatchBench.AssertBecomesAsync(() => held.IsCompleted, "no look came");

        var waiting = _bench.Watch.WaitForTheFirstRoundAsync(CancellationToken.None);

        Assert.That(await CameraBench.OutcomeOfAsync(waiting), Is.Null);
        _bench.LetTheLookGo();
        await CameraBench.OutcomeOfAsync(moving);
    }
}
