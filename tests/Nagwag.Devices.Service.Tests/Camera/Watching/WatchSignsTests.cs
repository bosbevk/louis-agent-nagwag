using Nagwag.Devices.Contract.Camera.Watching;
using Nagwag.Devices.Contract.Presence;
using static Nagwag.Devices.Service.Tests.Camera.Watching.WatchScene;

namespace Nagwag.Devices.Service.Tests.Camera.Watching;

/// <summary>
/// What one sensor alone may do for a watch: each new movement it notices opens the camera for a minute, and no hour
/// has more than fifteen of those. A loose wire says yes for ever, and must never keep a camera open.
/// </summary>
public class WatchSignsTests
{
    private static readonly TimeSpan TenSeconds = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan OneMinute = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan FiveMinutes = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan FifteenMinutes = TimeSpan.FromMinutes(15);
    private static readonly (WatchState, WatchReason?) AloneTooLong =
        (WatchState.NotAllowed, WatchReason.OneSensorAlone);
    private static readonly (WatchState, WatchReason?) UsedUp =
        (WatchState.NotAllowed, WatchReason.OneSensorUsedUp);

    private WatchScene _scene = null!;

    /// <summary>A lease nobody has asked for.</summary>
    [SetUp]
    public void SetUp() => _scene = new WatchScene();

    /// <summary>A sensor that says yes all day opens the camera for one minute, and never again alone.</summary>
    [TestCase(true, false, TestName = "AStuckRadar_HoldsTheCameraOneMinuteInADay")]
    [TestCase(false, true, TestName = "AStuckHeatSensor_HoldsTheCameraOneMinuteInADay")]
    public void OneStuckSensor_HoldsTheCameraOneMinuteInADay(bool radar, bool heat)
    {
        var began = _scene.Clock.GetUtcNow();
        _scene.See(radar: false, heat: false);
        _scene.See(radar, heat);

        var open = _scene.AskFor(TimeSpan.FromDays(1), radar, heat);

        var ended = _scene.Lease.Look(Cool);
        Assert.Multiple(() =>
        {
            Assert.That(open, Is.EqualTo(OneMinute));
            Assert.That(Said(ended), Is.EqualTo(AloneTooLong));
            Assert.That(ended.SinceUtc, Is.EqualTo(began + OneMinute));
        });
    }

    /// <summary>
    /// A wire that already says yes when the Eye starts is no movement: nobody saw it rise. Once it was quiet, its next
    /// yes is one.
    /// </summary>
    [Test]
    public void ASensorThatSaysYesAtTheStart_OpensNothing_UntilItWasQuiet()
    {
        _scene.See(radar: true, heat: false);
        var atTheStart = _scene.AskFor(FiveMinutes, radar: true);
        var said = _scene.Lease.Look(Cool);

        _scene.Notice();

        Assert.Multiple(() =>
        {
            Assert.That(atTheStart, Is.EqualTo(TimeSpan.Zero));
            Assert.That(Said(said), Is.EqualTo(AloneTooLong));
            Assert.That(_scene.Ask(Cool).State, Is.EqualTo(WatchState.Open));
        });
    }

    /// <summary>A sensor whose word didn't count wasn't seen quiet, so its next yes is nothing new.</summary>
    [Test]
    public void AYesAfterASensorWasOut_IsNoNewMovement()
    {
        _scene.Notice();
        _scene.AskFor(OneMinute, radar: true);

        _scene.See(radar: null, heat: false);
        _scene.See(radar: true, heat: false);

        Assert.That(Said(_scene.Ask(Cool)), Is.EqualTo(AloneTooLong));
    }

    /// <summary>
    /// Somebody keeps moving, and the heat sensor says yes the whole time. Each rise of its line is a new movement, so
    /// the camera stays open past the first minute, until the hour's fifteen are gone.
    /// </summary>
    [Test]
    public void EachRiseUnderOneLongYes_IsANewMovement()
    {
        _scene.See(radar: false, heat: false);
        _scene.See(radar: false, heat: true);
        var open = TimeSpan.Zero;

        for (var count = 0; count < 60; count++)
        {
            open += _scene.AskFor(TimeSpan.FromSeconds(30), heat: true);
            _scene.RiseAgain();
        }

        Assert.Multiple(() =>
        {
            Assert.That(open, Is.EqualTo(FifteenMinutes));
            Assert.That(Said(_scene.Ask(Cool)), Is.EqualTo(UsedUp));
        });
    }

    /// <summary>
    /// A rise while the heat sensor's word doesn't count opens nothing then. It counts once the sensor is trusted again
    /// and still says yes, and not when it says no by then.
    /// </summary>
    [TestCase(true, WatchState.Open)]
    [TestCase(false, WatchState.NotAllowed)]
    public void ARiseWhileTheSensorWasOut_CountsOnlyWithAYes(bool saysYesAfter, WatchState expected)
    {
        _scene.See(radar: false, heat: false);
        _scene.RiseAgain(heat: null);
        var whileOut = _scene.Ask(Cool).State;

        // Put in the sensor's own word, with no rise of its own.
        _scene.Lease.Read(new PresenceReply(null, new HeatReading(saysYesAfter), [], [], []), 1);
        _scene.Lease.Read(new PresenceReply(null, new HeatReading(true), [], [], []), 1);

        Assert.That((whileOut, _scene.Ask(Cool).State), Is.EqualTo((WatchState.NotAllowed, expected)));
    }

    /// <summary>Each new movement allows a minute, whichever sensor notices it, with no word of the other.</summary>
    [Test]
    public void EachNewMovement_AllowsAMinute([Values] bool isTheRadar)
    {
        var open = TimeSpan.Zero;
        for (var count = 0; count < 5; count++)
        {
            _scene.See(isTheRadar, !isTheRadar);
            open += _scene.AskFor(TwoSeconds, isTheRadar, !isTheRadar);
            open += _scene.AskFor(FiveMinutes);
        }

        // The first yes of all is no movement, since nothing was seen quiet before it.
        Assert.That(open, Is.EqualTo(4 * OneMinute));
    }

    /// <summary>
    /// A wire that comes and goes makes each yes look like a new movement, and still has fifteen minutes an hour and
    /// no more, whichever hour one takes.
    /// </summary>
    [TestCase(2)]
    [TestCase(14)]
    [TestCase(60)]
    [TestCase(100)]
    public void ASensorThatComesAndGoes_HasFifteenMinutesInAnyHour(int secondsApart)
    {
        var opened = new List<TimeSpan>();
        for (var at = TimeSpan.Zero; at < TimeSpan.FromHours(5); at += TwoSeconds)
        {
            if (at.TotalSeconds % secondsApart < 2) _scene.Notice();
            if (_scene.AskFor(TwoSeconds) > TimeSpan.Zero) opened.Add(at);
        }

        var mostInAnHour = opened.Max(from =>
            TwoSeconds * opened.Count(at => at >= from && at < from + TimeSpan.FromHours(1)));
        Assert.Multiple(() =>
        {
            Assert.That(mostInAnHour, Is.EqualTo(FifteenMinutes));
            Assert.That(opened[^1], Is.GreaterThan(TimeSpan.FromHours(4)), "it comes back each hour");
        });
    }

    /// <summary>Both sensors share one count, and once it is used up a new movement of either hears so.</summary>
    [Test]
    public void TheFifteenMinutes_AreOfBothSensorsTogether()
    {
        for (var count = 0; count < 15; count++)
        {
            var isTheRadar = count % 2 == 0;
            _scene.See(radar: false, heat: false);
            _scene.See(isTheRadar, !isTheRadar);
            Assert.That(_scene.AskFor(OneMinute), Is.EqualTo(OneMinute));
        }

        _scene.See(radar: false, heat: true);
        var heat = _scene.Ask(Cool);
        _scene.Clock.Advance(TenSeconds + TimeSpan.FromTicks(1));
        _scene.Notice();
        var radar = _scene.Ask(Cool);

        Assert.That(new[] { heat, radar }.Select(Said), Is.All.EqualTo(UsedUp));
    }

    /// <summary>
    /// The fifteen minutes can end in the middle of a movement. The camera is held until then and not a moment longer.
    /// </summary>
    [Test]
    public void UsedUpInTheMiddleOfAMovement_ItEndsThere()
    {
        for (var count = 0; count < 14; count++)
        {
            _scene.Notice();
            _scene.AskFor(OneMinute);
        }

        _scene.Notice();
        _scene.AskFor(TimeSpan.FromSeconds(30));
        _scene.Notice();
        _scene.AskFor(TimeSpan.FromSeconds(26));
        var left = _scene.Lease.HeldUntil?.FindTimeLeft(_scene.Clock);

        _scene.AskFor(TimeSpan.FromSeconds(4));

        Assert.Multiple(() =>
        {
            Assert.That(left, Is.EqualTo(TimeSpan.FromSeconds(4)));
            Assert.That(Said(_scene.Lease.Look(Cool)), Is.EqualTo(UsedUp));
        });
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

    /// <summary>What both together allow uses up nothing of what one alone has, and needs none of it.</summary>
    [Test]
    public void BothTogether_TakeNothingOfTheFifteenMinutes()
    {
        _scene.NoticeByBoth();
        _scene.AskFor(TimeSpan.FromMinutes(20), radar: true, heat: true);
        _scene.AskFor(FiveMinutes + TenSeconds);

        var alone = UseUpTheHour();
        _scene.NoticeByBoth();

        Assert.Multiple(() =>
        {
            Assert.That(alone, Is.EqualTo(FifteenMinutes));
            Assert.That(_scene.Ask(Cool).State, Is.EqualTo(WatchState.Open));
        });
    }

    /// <summary>
    /// With one sensor's time used up, both open the camera when they notice something up to ten seconds apart. Further
    /// apart they are two movements, each noticed by one alone.
    /// </summary>
    [TestCase(0, 0, WatchState.Open)]
    [TestCase(10, 0, WatchState.Open)]
    [TestCase(10, 1, WatchState.NotAllowed)]
    public void OnlyBothWithinTenSeconds_AreTogether(int secondsApart, int ticksMore, WatchState expected)
    {
        UseUpTheHour();
        _scene.Notice();

        _scene.Clock.Advance(TimeSpan.FromSeconds(secondsApart) + TimeSpan.FromTicks(ticksMore));
        _scene.See(radar: false, heat: true);

        Assert.That(_scene.Ask(Cool).State, Is.EqualTo(expected));
    }

    /// <summary>A program that is away for a moment gets only what is left of the same movement's minute.</summary>
    [Test]
    public void AWatchTakenUpAgain_HasOnlyWhatIsLeft()
    {
        _scene.Notice();
        var before = _scene.AskFor(TimeSpan.FromSeconds(20), radar: true);
        _scene.Clock.Advance(TimeSpan.FromSeconds(20));
        _scene.See(radar: true, heat: false);

        var after = _scene.AskFor(FiveMinutes, radar: true);

        Assert.That((before, after), Is.EqualTo((TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(20))));
    }

    /// <summary>What one sensor notices while nobody watches uses up none of the fifteen minutes.</summary>
    [Test]
    public void ASignNobodyWatchedBy_UsesNothingUp()
    {
        for (var count = 0; count < 30; count++)
        {
            _scene.Notice();
            _scene.Lease.Look(Cool);
            _scene.Clock.Advance(OneMinute);
        }

        Assert.That(UseUpTheHour(), Is.EqualTo(FifteenMinutes));
    }

    /// <summary>A slowed camera has no more time by one movement than an open one, and uses up none of it.</summary>
    [Test]
    public void ASlowedCamera_EndsForOneSensorAloneToo()
    {
        _scene.Notice();
        _scene.AskFor(OneMinute - TwoSeconds, radar: true, now: Warm);
        var justBefore = _scene.Lease.Look(Warm);

        _scene.AskFor(TwoSeconds, radar: true, now: Warm);
        var ended = _scene.Lease.Look(Warm);

        Assert.Multiple(() =>
        {
            Assert.That(justBefore.State, Is.EqualTo(WatchState.Slowed));
            Assert.That(Said(ended), Is.EqualTo(AloneTooLong));
            Assert.That(UseUpTheHour(), Is.EqualTo(FifteenMinutes));
        });
    }

    /// <summary>One sensor notices something new each half minute for twenty minutes. How long it was open.</summary>
    private TimeSpan UseUpTheHour()
    {
        var open = TimeSpan.Zero;
        for (var count = 0; count < 40; count++)
        {
            _scene.Notice();
            open += _scene.AskFor(TimeSpan.FromSeconds(30));
        }

        return open;
    }
}
