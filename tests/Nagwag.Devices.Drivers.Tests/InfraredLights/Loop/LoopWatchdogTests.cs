using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.InfraredLights.Loop;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Loop;

/// <summary>
/// The watchdog checks the last pass's stamp every period on its own timer, and calls monitoring lost once the stamp
/// is older than the stale age or the loop has ended, waiting for nothing.
/// </summary>
public sealed class LoopWatchdogTests
{
    private static readonly TimeSpan Period = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan StaleAge = TimeSpan.FromSeconds(5);

    private FakeTimeProvider _time = null!;
    private bool _loopHasEnded;
    private int _losses;

    /// <summary>A fresh clock, a running loop and no losses for each test.</summary>
    [SetUp]
    public void StartFresh()
    {
        _time = new FakeTimeProvider();
        _loopHasEnded = false;
        _losses = 0;
    }

    /// <summary>A stamp exactly the stale age old is still fresh; one tick older is lost.</summary>
    [Test]
    public void AStampOlderThanTheStaleAge_IsLostAtTheNextTick()
    {
        using var watchdog = Started();

        Tick(5);
        var lossesAtTheStaleAge = _losses;
        Tick(1);

        Assert.Multiple(() =>
        {
            Assert.That(lossesAtTheStaleAge, Is.Zero);
            Assert.That(_losses, Is.EqualTo(1));
        });
    }

    /// <summary>A fresh stamp at each tick keeps monitoring.</summary>
    [Test]
    public void AFreshStamp_KeepsMonitoring()
    {
        using var watchdog = Started();

        for (var tick = 0; tick < 10; tick++)
        {
            Tick(1);
            watchdog.Stamp(_time.GetTimestamp());
        }

        Assert.That(_losses, Is.Zero);
    }

    /// <summary>A loop that has ended is lost at the next tick, however fresh its last stamp.</summary>
    [Test]
    public void ALoopThatHasEnded_IsLostAtTheNextTick()
    {
        using var watchdog = Started();

        _loopHasEnded = true;
        Tick(1);

        Assert.That(_losses, Is.EqualTo(1));
    }

    /// <summary>The stamp reads stale the moment it passes the stale age, between two ticks.</summary>
    [Test]
    public void TheStamp_ReadsStaleBetweenTicks()
    {
        using var watchdog = Started();

        Tick(5);
        _time.Advance(TimeSpan.FromMilliseconds(500));

        Assert.Multiple(() =>
        {
            Assert.That(watchdog.IsFresh, Is.False);
            Assert.That(_losses, Is.Zero);
        });
    }

    /// <summary>
    /// A wall clock stepped back an hour, by a time server or a hand, still finds a stalled loop stale at the stale
    /// age: staleness is measured on the device's own steady clock.
    /// </summary>
    [Test]
    public void AClockSteppedBack_StillFindsAStalledLoopStale()
    {
        var time = new SteppedClock();
        _time = time;
        using var watchdog = Started();

        time.StepBack(TimeSpan.FromHours(1));
        Tick(6);

        Assert.That(_losses, Is.EqualTo(1));
    }

    /// <summary>A watchdog stamped now, ticking every period.</summary>
    private LoopWatchdog Started()
    {
        var watchdog = new LoopWatchdog(_time, StaleAge, () => _loopHasEnded, () => _losses++);
        watchdog.Stamp(_time.GetTimestamp());
        watchdog.Start(Period);
        return watchdog;
    }

    /// <summary>Moves the clock on by whole periods, one at a time.</summary>
    private void Tick(int periods)
    {
        for (var period = 0; period < periods; period++)
            _time.Advance(Period);
    }

    /// <summary>
    /// A fake clock whose wall time can step back, as a device's can, while its steady time and its timers run on.
    /// </summary>
    private sealed class SteppedClock : FakeTimeProvider
    {
        private TimeSpan _back;

        /// <summary>Steps the wall time back by this much from now on.</summary>
        public void StepBack(TimeSpan by) => _back += by;

        /// <summary>The wall time, less every step back.</summary>
        public override DateTimeOffset GetUtcNow() => base.GetUtcNow() - _back;

        /// <summary>
        /// The steady time, which no step touches; the fake would otherwise derive it from the wall time.
        /// </summary>
        public override long GetTimestamp() => base.GetUtcNow().UtcTicks;
    }
}
