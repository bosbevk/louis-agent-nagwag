using Nagwag.Devices.Contract.Camera.Watching;
using static Nagwag.Devices.Service.Tests.Camera.Watching.WatchScene;

namespace Nagwag.Devices.Service.Tests.Camera.Watching;

/// <summary>
/// What one sensor alone may do for a watch: open the camera once and hold it for five minutes at most, until both
/// have noticed something again. A loose wire says yes for ever, and must never keep a camera open.
/// </summary>
public class WatchSignsTests
{
    private static readonly TimeSpan TenSeconds = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan FiveMinutes = TimeSpan.FromMinutes(5);
    private static readonly (WatchState, WatchReason?) AloneTooLong =
        (WatchState.NotAllowed, WatchReason.OneSensorAlone);

    private WatchScene _scene = null!;

    /// <summary>A lease nobody has asked for.</summary>
    [SetUp]
    public void SetUp() => _scene = new WatchScene();

    /// <summary>A sensor that says yes all day opens the camera for five minutes, and never again alone.</summary>
    [TestCase(true, false, TestName = "AStuckRadar_HoldsTheCameraFiveMinutesInADay")]
    [TestCase(false, true, TestName = "AStuckHeatSensor_HoldsTheCameraFiveMinutesInADay")]
    public void OneStuckSensor_HoldsTheCameraFiveMinutesInADay(bool radar, bool heat)
    {
        var began = _scene.Clock.GetUtcNow();
        _scene.See(radar, heat);

        var open = _scene.AskFor(TimeSpan.FromDays(1), radar, heat);

        var ended = _scene.Lease.Look(Cool);
        Assert.Multiple(() =>
        {
            Assert.That(open, Is.EqualTo(FiveMinutes));
            Assert.That(Said(ended), Is.EqualTo(AloneTooLong));
            Assert.That(ended.SinceUtc, Is.EqualTo(began + FiveMinutes));
        });
    }

    /// <summary>A wire that comes and goes gains nothing, though each yes looks like a new movement.</summary>
    [Test]
    public void ASensorThatComesAndGoes_GetsNoMoreTime()
    {
        var open = TimeSpan.Zero;
        for (var count = 0; count < 100; count++)
        {
            _scene.Notice();
            open += _scene.AskFor(TimeSpan.FromMinutes(1));
        }

        Assert.That(open, Is.EqualTo(FiveMinutes));
    }

    /// <summary>
    /// Both together hold the camera for as long as they go on. Once only one is left, it closes five minutes after
    /// the last time both noticed something, and doesn't open for that one again.
    /// </summary>
    [Test]
    public void OnceOnlyOneIsLeft_ItEndsFiveMinutesAfterBoth()
    {
        _scene.NoticeByBoth();
        var together = _scene.AskFor(TimeSpan.FromMinutes(20), radar: true, heat: true);

        var alone = _scene.AskFor(TimeSpan.FromHours(1), radar: true);

        Assert.Multiple(() =>
        {
            Assert.That(together, Is.EqualTo(TimeSpan.FromMinutes(20)));

            // The heat sensor's last yes still goes together with the radar for ten seconds.
            Assert.That(alone, Is.EqualTo(FiveMinutes + TenSeconds));
        });
    }

    /// <summary>
    /// Once both have noticed something again, together or up to ten seconds apart, the camera opens again.
    /// </summary>
    [TestCase(0)]
    [TestCase(10)]
    public void BothAgain_OpenItAgain(int secondsApart)
    {
        _scene.Notice();
        _scene.AskFor(TimeSpan.FromMinutes(6));
        _scene.Notice();
        var alone = _scene.Ask(Cool);

        _scene.Clock.Advance(TimeSpan.FromSeconds(secondsApart));
        _scene.See(radar: false, heat: true);
        var both = _scene.Ask(Cool);

        Assert.Multiple(() =>
        {
            Assert.That(Said(alone), Is.EqualTo(AloneTooLong));
            Assert.That(both.State, Is.EqualTo(WatchState.Open));
        });
    }

    /// <summary>Two sensors further apart than ten seconds are two movements, each noticed by one alone.</summary>
    [Test]
    public void TwoThatAreFarApart_AreNotTogether()
    {
        _scene.Notice();
        _scene.AskFor(TimeSpan.FromMinutes(6));
        _scene.Notice();

        _scene.Clock.Advance(TenSeconds + TimeSpan.FromTicks(1));
        _scene.See(radar: false, heat: true);

        Assert.That(Said(_scene.Ask(Cool)), Is.EqualTo(AloneTooLong));
    }

    /// <summary>
    /// A program that is away for a moment gets the camera back by one sensor alone, but only for what is left of the
    /// same five minutes.
    /// </summary>
    [Test]
    public void AWatchTakenUpAgain_HasOnlyWhatIsLeft()
    {
        _scene.Notice();
        var before = _scene.AskFor(TimeSpan.FromMinutes(2), radar: true);
        _scene.Clock.Advance(TimeSpan.FromMinutes(1));
        _scene.Notice();

        var after = _scene.AskFor(TimeSpan.FromMinutes(10), radar: true);

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.EqualTo(TimeSpan.FromMinutes(2)));
            Assert.That(after, Is.EqualTo(TimeSpan.FromMinutes(2)));
        });
    }

    /// <summary>What one sensor notices while nobody watches uses up none of its five minutes.</summary>
    [Test]
    public void ASignNobodyWatchedBy_UsesNothingUp()
    {
        for (var count = 0; count < 10; count++)
        {
            _scene.Notice();
            _scene.Lease.Look(Cool);
            _scene.Clock.Advance(TimeSpan.FromMinutes(1));
        }

        _scene.Notice();

        Assert.That(_scene.AskFor(TimeSpan.FromMinutes(10), radar: true), Is.EqualTo(FiveMinutes));
    }

    /// <summary>A slowed camera has no more time by one sensor alone than an open one.</summary>
    [Test]
    public void ASlowedCamera_EndsForOneSensorAloneToo()
    {
        _scene.Notice();
        _scene.AskFor(FiveMinutes - TwoSeconds, radar: true, now: Warm);
        var justBefore = _scene.Lease.Look(Warm);

        _scene.AskFor(TwoSeconds, radar: true, now: Warm);

        Assert.Multiple(() =>
        {
            Assert.That(justBefore.State, Is.EqualTo(WatchState.Slowed));
            Assert.That(Said(_scene.Lease.Look(Warm)), Is.EqualTo(AloneTooLong));
        });
    }
}
