using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Watch;

/// <summary>
/// The heat watch starts once and stops once, and says so when it is started after that. Its stop reads nothing more,
/// and waits 2 seconds at most, whatever is stuck.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HeatWatchStopTests
{
    private WatchBench _bench = null!;

    /// <summary>A watch that hasn't started.</summary>
    [SetUp]
    public void FitTheWatch() => _bench = new WatchBench();

    /// <summary>Lets go of what still hangs, and ends the watch.</summary>
    [TearDown]
    public Task EndTheWatchAsync() => _bench.EndAsync();

    /// <summary>A second start changes nothing: there is still one look in each round.</summary>
    [Test]
    public async Task ASecondStart_DoesNothing()
    {
        await _bench.StartAsync();
        _bench.Watch.Start(_bench.TakeLook);
        await _bench.RunRoundAsync();
        await _bench.RunRoundAsync();

        Assert.That(_bench.Looks, Has.Length.EqualTo(3));
    }

    /// <summary>Once the stop has ended nothing is read any more, and a second one ends at once.</summary>
    [Test]
    public async Task AfterTheStop_NothingIsRead()
    {
        await _bench.StartAsync();
        await AssertStopsAsync(_bench.Watch.StopAsync());
        for (var round = 0; round < 3; round++) _bench.MoveToTheNextRound();

        // The rounds are over, and not only quiet, so no late one can come after this.
        await AssertStopsAsync(_bench.Watch.StopAsync());
        Assert.That((_bench.Pi.StartedReads, _bench.Power.StartedReads), Is.EqualTo((1, 1)));
        Assert.That(_bench.LastRoundEnded, Is.EqualTo(TimeSpan.Zero), "when the last round ended");
    }

    /// <summary>
    /// A watch that was stopped, whether or not it ever ran, can't start again, and says so, so nobody takes the
    /// camera for watched.
    /// </summary>
    [Test]
    public async Task AStoppedWatch_RefusesToStart([Values] bool ran)
    {
        if (ran) await _bench.StartAsync();
        await AssertStopsAsync(_bench.Watch.StopAsync());

        Assert.That(() => _bench.Watch.Start(_bench.TakeLook), Throws.InvalidOperationException);
        Assert.That(_bench.Pi.StartedReads, Is.EqualTo(ran ? 1 : 0));
    }

    /// <summary>
    /// The stop comes while a read hangs. It waits for that read no longer than its 2 seconds, and what the read says
    /// afterwards goes to nobody.
    /// </summary>
    [Test]
    public async Task AStopWhileAReadHangs_EndsAfterTwoSeconds()
    {
        var hung = _bench.HangThePower();
        _bench.Watch.Start(_bench.TakeLook);
        await WatchBench.ReachAsync(hung);

        var stopping = _bench.Watch.StopAsync();
        _bench.Clock.Advance(HeatLimits.WatchStopDeadline - WatchBench.OneTick);
        Assert.That(await CameraBench.IsStillWaitingAsync(stopping), Is.True, "just before its 2 seconds are over");

        _bench.Clock.Advance(WatchBench.OneTick);
        await AssertStopsAsync(stopping);
        Assert.That(_bench.Looks, Is.Empty);
    }

    /// <summary>
    /// A slow read answers after the stop was asked for. The stop ends with it, and that look goes to nobody, since
    /// whoever would take it is closing down.
    /// </summary>
    [Test]
    public async Task ALookThatComesAfterTheStop_GoesToNobody()
    {
        var slow = _bench.HangThePower();
        _bench.Watch.Start(_bench.TakeLook);
        await WatchBench.ReachAsync(slow);

        var stopping = _bench.Watch.StopAsync();
        slow.LetGo();
        await AssertStopsAsync(stopping);
        Assert.That(_bench.Looks, Is.Empty);
    }

    /// <summary>
    /// The watch itself is stuck, in whoever takes its looks, and no deadline of a read ends that. The stop leaves it
    /// after 2 seconds, with no failure.
    /// </summary>
    [Test]
    public async Task AStopWhileTheWatchIsStuck_EndsAfterTwoSeconds()
    {
        var held = _bench.HoldLooks();
        _bench.Watch.Start(_bench.TakeLook);
        await WatchBench.AssertBecomesAsync(() => held.IsCompleted, "no look came");

        var stopping = _bench.Watch.StopAsync();
        _bench.Clock.Advance(HeatLimits.WatchStopDeadline - WatchBench.OneTick);
        Assert.That(await CameraBench.IsStillWaitingAsync(stopping), Is.True, "just before its 2 seconds are over");

        _bench.Clock.Advance(WatchBench.OneTick);
        await AssertStopsAsync(stopping);
    }

    /// <summary>Sees this stop end well.</summary>
    private static async Task AssertStopsAsync(Task stopping) =>
        Assert.That(await CameraBench.OutcomeOfAsync(stopping), Is.Null);
}
