using Nagwag.Devices.Contract.Camera.Watching;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Service.Camera.Watching;
using Nagwag.Devices.Service.Tests.Clocks;
using static Nagwag.Devices.Service.Tests.Camera.Watching.WatchScene;

namespace Nagwag.Devices.Service.Tests.Camera.Watching;

/// <summary>
/// When a watch may have the camera open: only while somebody goes on asking, only after the Eye's own sensors noticed
/// something, and never against the heat or the Eye's state.
/// </summary>
public class WatchLeaseTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);
    private static readonly TimeSpan TenSeconds = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan FiveMinutes = TimeSpan.FromMinutes(5);
    private static readonly WatchConditions NotInThisState = Cool with { IsAllowedByState = false };

    private WatchScene _scene = null!;

    /// <summary>A lease nobody has asked for.</summary>
    [SetUp]
    public void SetUp() => _scene = new WatchScene();

    /// <summary>Ten seconds after the last time somebody asked, the watch is over, and not an instant before.</summary>
    [Test]
    public void NotRenewedForTenSeconds_IsOver()
    {
        _scene.Notice();
        _scene.Ask(Cool);

        _scene.Clock.Advance(TenSeconds - Tick);
        var justBefore = _scene.Lease.Look(Cool);
        _scene.Clock.Advance(Tick);
        var atTen = _scene.Lease.Look(Cool);

        Assert.Multiple(() =>
        {
            Assert.That(justBefore.State, Is.EqualTo(WatchState.Open));
            Assert.That(Said(atTen), Is.EqualTo((WatchState.NotAllowed, WatchReason.NotRenewed)));
        });
    }

    /// <summary>Without a sign from the sensors the camera never opens, however long somebody asks.</summary>
    [Test]
    public void WithNoSensorSign_ItNeverOpens()
    {
        for (var asked = 0; asked < 200; asked++)
        {
            _scene.See(radar: false, heat: false);
            Assert.That(Said(_scene.Ask(Cool)), Is.EqualTo((WatchState.NotAllowed, WatchReason.NoSign)));
            _scene.Clock.Advance(TwoSeconds);
        }
    }

    /// <summary>A sign of ten seconds ago opens the camera, and an older one doesn't.</summary>
    [Test]
    public void OnlyASignOfTheLastTenSeconds_OpensIt()
    {
        _scene.Notice();
        _scene.Clock.Advance(TenSeconds + Tick);
        var tooOld = _scene.Ask(Cool);

        _scene.Notice();
        _scene.Clock.Advance(TenSeconds);
        var recent = _scene.Ask(Cool);

        Assert.Multiple(() =>
        {
            Assert.That(tooOld.State, Is.EqualTo(WatchState.NotAllowed));
            Assert.That(recent.State, Is.EqualTo(WatchState.Open));
        });
    }

    /// <summary>The Eye's own look at the lease is no asking, so it never keeps a watch going.</summary>
    [Test]
    public void LookingAtIt_NeverRenewsIt()
    {
        _scene.Notice();
        var before = _scene.Lease.Look(Cool);
        _scene.Ask(Cool);

        for (var looked = 0; looked < 5; looked++)
        {
            _scene.Clock.Advance(TwoSeconds);
            _scene.Notice();
            _scene.Lease.Look(Cool);
        }

        Assert.Multiple(() =>
        {
            Assert.That(Said(before), Is.EqualTo((WatchState.NotAllowed, WatchReason.NotRenewed)));
            Assert.That(Said(_scene.Lease.Look(Cool)), Is.EqualTo((WatchState.NotAllowed, WatchReason.NotRenewed)));
        });
    }

    /// <summary>
    /// Asking never opens the camera, whatever the sensors say: the answer is the Eye's last look, and only its next
    /// one opens.
    /// </summary>
    [Test]
    public void Asking_NeverOpensIt()
    {
        _scene.NoticeByBoth();
        var first = _scene.Lease.Renew();
        var looked = _scene.Lease.Look(Cool);
        var opened = _scene.Lease.Renew();
        _scene.Lease.Look(Hot);
        _scene.NoticeByBoth();
        var afterHeat = _scene.Lease.Renew();
        _scene.Lease.Look(NotInThisState);
        var afterState = _scene.Lease.Renew();

        Assert.Multiple(() =>
        {
            Assert.That(Said(first), Is.EqualTo((WatchState.NotAllowed, WatchReason.NotRenewed)));
            Assert.That(opened, Is.EqualTo(looked));
            Assert.That(opened.State, Is.EqualTo(WatchState.Open));
            Assert.That(Said(afterHeat), Is.EqualTo((WatchState.Stopped, WatchReason.Heat)));
            Assert.That(Said(afterState), Is.EqualTo((WatchState.NotAllowed, WatchReason.DeviceState)));
        });
    }

    /// <summary>
    /// While it is renewed it stays open long after the last sign of both, and ends at five minutes without one.
    /// </summary>
    [Test]
    public void FiveMinutesWithoutASign_EndIt_ThoughItIsRenewed()
    {
        _scene.NoticeByBoth();
        _scene.AskFor(FiveMinutes - TwoSeconds);
        _scene.Clock.Advance(TwoSeconds - Tick);
        var justBefore = _scene.Ask(Cool);
        _scene.See(radar: false, heat: false);
        _scene.Clock.Advance(Tick);
        var atFive = _scene.Ask(Cool);

        Assert.Multiple(() =>
        {
            Assert.That(justBefore.State, Is.EqualTo(WatchState.Open));
            Assert.That(Said(atFive), Is.EqualTo((WatchState.NotAllowed, WatchReason.NoSign)));
        });
    }

    /// <summary>
    /// Each new sign of both sensors begins the five minutes again, and one after the end opens the camera again.
    /// </summary>
    [Test]
    public void ANewSign_KeepsItGoing_AndOpensItAgain()
    {
        _scene.NoticeByBoth();
        _scene.AskFor(TimeSpan.FromMinutes(4));
        _scene.NoticeByBoth();
        _scene.AskFor(TimeSpan.FromMinutes(4));
        var kept = _scene.Lease.Look(Cool);
        _scene.AskFor(TimeSpan.FromMinutes(2));
        var ended = _scene.Lease.Look(Cool);
        _scene.NoticeByBoth();

        Assert.Multiple(() =>
        {
            Assert.That(kept.State, Is.EqualTo(WatchState.Open));
            Assert.That(ended.State, Is.EqualTo(WatchState.NotAllowed));
            Assert.That(_scene.Lease.Look(Cool).State, Is.EqualTo(WatchState.Open));
        });
    }

    /// <summary>
    /// A watch that ran out is a new one when somebody asks again, even if nobody looked meanwhile. It needs a sign of
    /// its own, and the answer says when the old one ended.
    /// </summary>
    [Test]
    public void AWatchThatRanOut_NeedsANewSign()
    {
        var began = _scene.Clock.GetUtcNow();
        _scene.Notice();
        _scene.Ask(Cool);
        _scene.Clock.Advance(TenSeconds + TwoSeconds);

        var asked = _scene.Lease.Renew();
        var looked = _scene.Lease.Look(Cool);

        Assert.Multiple(() =>
        {
            Assert.That(Said(asked), Is.EqualTo((WatchState.NotAllowed, WatchReason.NotRenewed)));
            Assert.That(asked.SinceUtc, Is.EqualTo(began + TenSeconds));
            Assert.That(looked.State, Is.EqualTo(WatchState.NotAllowed));
        });
    }

    /// <summary>Two programs share it: one that stops asking doesn't end it for the other.</summary>
    [Test]
    public void OneProgramThatLeaves_EndsNothingForAnother()
    {
        _scene.Notice();
        _scene.Lease.Renew();
        _scene.AskFor(TimeSpan.FromSeconds(20));

        Assert.That(_scene.Lease.Look(Cool).State, Is.EqualTo(WatchState.Open));
    }

    /// <summary>
    /// The heat and the Eye's state win over a watch that is renewed with somebody in view, the heat told first.
    /// </summary>
    [Test]
    public void HeatAndTheEyesState_AlwaysWin()
    {
        _scene.Notice();
        _scene.Ask(Cool);

        Assert.Multiple(() =>
        {
            Assert.That(Said(_scene.Ask(Warm)), Is.EqualTo((WatchState.Slowed, WatchReason.Heat)));
            Assert.That(Said(_scene.Ask(Hot)), Is.EqualTo((WatchState.Stopped, WatchReason.Heat)));
            Assert.That(Said(_scene.Ask(NotInThisState)), Is.EqualTo((WatchState.NotAllowed, WatchReason.DeviceState)));
            Assert.That(Said(_scene.Ask(Warm with { IsAllowedByState = false })),
                Is.EqualTo((WatchState.NotAllowed, WatchReason.DeviceState)));
            Assert.That(Said(_scene.Ask(Hot with { IsAllowedByState = false })),
                Is.EqualTo((WatchState.Stopped, WatchReason.Heat)));
        });
    }

    /// <summary>
    /// A camera held back because nobody can tell how warm it is says so, slowed or stopped, and is never told as warm.
    /// A heat with no word at all counts as too hot.
    /// </summary>
    [Test]
    public void AHeatNobodyCanRead_IsToldAsUnread()
    {
        _scene.Notice();

        Assert.Multiple(() =>
        {
            Assert.That(Said(_scene.Ask(HeatOf(WarmthStage.Slowed, PartReason.HeatUnread))),
                Is.EqualTo((WatchState.Slowed, WatchReason.HeatUnread)));
            Assert.That(Said(_scene.Ask(HeatOf(WarmthStage.Stopped, PartReason.HeatUnread))),
                Is.EqualTo((WatchState.Stopped, WatchReason.HeatUnread)));
            Assert.That(Said(_scene.Ask(Cool with { Heat = null })),
                Is.EqualTo((WatchState.Stopped, WatchReason.HeatUnread)));
        });
    }

    /// <summary>
    /// A camera that turns warm goes on slowed with its older sign, and needs a new one to open again once it is cool.
    /// </summary>
    [Test]
    public void ACameraThatTurnsWarm_GoesOnSlowed_AndNeedsANewSignToOpen()
    {
        _scene.Notice();
        _scene.AskFor(TimeSpan.FromSeconds(30));

        var slowed = _scene.Ask(Warm);
        var stillSlowed = _scene.Ask(Warm);
        var cooled = _scene.Ask(Cool);
        _scene.NoticeByBoth();
        var openAgain = _scene.Ask(Cool);

        Assert.Multiple(() =>
        {
            Assert.That(slowed.State, Is.EqualTo(WatchState.Slowed));
            Assert.That(stillSlowed.State, Is.EqualTo(WatchState.Slowed));
            Assert.That(cooled.State, Is.EqualTo(WatchState.NotAllowed));
            Assert.That(openAgain.State, Is.EqualTo(WatchState.Open));
        });
    }

    /// <summary>
    /// After the heat stopped it, or the Eye's state refused it, a sign from before never opens the camera again,
    /// slowed neither.
    /// </summary>
    [Test]
    public void AfterAStop_AnOldSignOpensNothing([Values] bool byHeat, [Values] bool isWarmAfter)
    {
        _scene.NoticeByBoth();
        _scene.AskFor(TimeSpan.FromMinutes(1));

        var stopped = _scene.Ask(byHeat ? Hot : NotInThisState);
        var after = _scene.Ask(isWarmAfter ? Warm : Cool);

        Assert.Multiple(() =>
        {
            Assert.That(stopped.State, Is.EqualTo(byHeat ? WatchState.Stopped : WatchState.NotAllowed));
            Assert.That(Said(after), Is.EqualTo((WatchState.NotAllowed, WatchReason.NoSign)));
        });
    }

    /// <summary>A slowed watch begins only on a sign, never without one or on one that is too old.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public void ASlowedWatch_BeginsOnlyOnANewSign(bool hasAnOldSign)
    {
        if (hasAnOldSign) _scene.NoticeByBoth();
        _scene.Clock.Advance(TenSeconds + Tick);
        _scene.See(radar: false, heat: false);

        Assert.That(Said(_scene.Ask(Warm)), Is.EqualTo((WatchState.NotAllowed, WatchReason.NoSign)));
    }

    /// <summary>A slowed watch ends five minutes after the last sign too, though it is renewed.</summary>
    [Test]
    public void ASlowedWatch_EndsForWantOfASign()
    {
        _scene.NoticeByBoth();
        _scene.AskFor(FiveMinutes - TwoSeconds, now: Warm);
        var justBefore = _scene.Lease.Look(Warm);

        _scene.AskFor(TwoSeconds, now: Warm);

        Assert.Multiple(() =>
        {
            Assert.That(justBefore.State, Is.EqualTo(WatchState.Slowed));
            Assert.That(Said(_scene.Lease.Look(Warm)), Is.EqualTo((WatchState.NotAllowed, WatchReason.NoSign)));
        });
    }

    /// <summary>
    /// A sensor whose word doesn't count gives no sign, and never makes "nobody noticed anything" of it. The heat
    /// sensor's quiet alone is no such word either.
    /// </summary>
    [Test]
    public void ASensorThatDoesNotCount_IsNoSign_AndNoQuietEither()
    {
        var neverRead = _scene.Ask(Cool);
        _scene.See(radar: null, heat: null);
        var bothOut = _scene.Ask(Cool);
        _scene.See(radar: null, heat: false);
        var radarOut = _scene.Ask(Cool);
        _scene.See(radar: false, heat: null);
        var radarQuiet = _scene.Ask(Cool);
        _scene.Clock.Advance(TenSeconds + Tick);
        var radarLongUnread = _scene.Ask(Cool);

        Assert.Multiple(() =>
        {
            Assert.That(new[] { neverRead, bothOut, radarOut, radarLongUnread }.Select(Said),
                Is.All.EqualTo((WatchState.NotAllowed, WatchReason.SensorsNotCounted)));
            Assert.That(Said(radarQuiet), Is.EqualTo((WatchState.NotAllowed, WatchReason.NoSign)));
        });
    }

    /// <summary>One sensor that counts is enough to open the camera, whichever it is.</summary>
    [TestCase(true, null)]
    [TestCase(null, true)]
    public void OneSensorThatCounts_IsEnoughToOpen(bool? radar, bool? heat)
    {
        _scene.See(radar is null ? null : false, heat is null ? null : false);
        _scene.See(radar, heat);

        Assert.That(_scene.Ask(Cool).State, Is.EqualTo(WatchState.Open));
    }

    /// <summary>
    /// Each answer says since when it is so, the same moment while nothing changes, and a watch that ran out while
    /// nobody looked says when it really ended.
    /// </summary>
    [Test]
    public void EachAnswer_SaysSinceWhen()
    {
        var began = _scene.Clock.GetUtcNow();
        _scene.Notice();
        var opened = _scene.Ask(Cool);
        _scene.Clock.Advance(TwoSeconds);
        var stillOpen = _scene.Ask(Cool);
        _scene.Clock.Advance(TimeSpan.FromMinutes(1));
        var ranOut = _scene.Lease.Look(Cool);
        var stillOut = _scene.Lease.Look(Cool);
        var stopped = _scene.Lease.Look(Hot);

        Assert.Multiple(() =>
        {
            Assert.That(opened.SinceUtc, Is.EqualTo(began));
            Assert.That(stillOpen.SinceUtc, Is.EqualTo(began));
            Assert.That(ranOut.SinceUtc, Is.EqualTo(began + TwoSeconds + TenSeconds));
            Assert.That(stillOut.SinceUtc, Is.EqualTo(ranOut.SinceUtc));
            Assert.That(stopped.SinceUtc, Is.EqualTo(_scene.Clock.GetUtcNow()));
        });
    }

    /// <summary>A watch that ends for want of a sign says when its five minutes were over.</summary>
    [Test]
    public void AWatchWithoutASign_SaysWhenItEnded()
    {
        var noticed = _scene.Clock.GetUtcNow();
        _scene.NoticeByBoth();
        _scene.AskFor(FiveMinutes - TwoSeconds);
        _scene.Clock.Advance(TimeSpan.FromSeconds(5));

        var ended = _scene.Lease.Look(Cool);

        Assert.That((ended.State, ended.SinceUtc), Is.EqualTo((WatchState.NotAllowed, noticed + FiveMinutes)));
    }

    /// <summary>Setting the Eye's clock back gives nobody more time.</summary>
    [Test]
    public void AClockSetBack_MakesNothingLonger()
    {
        _scene.Notice();
        _scene.Ask(Cool);

        _scene.Clock.Jump(TimeSpan.FromHours(-1));
        _scene.Clock.Advance(TenSeconds);

        Assert.That(Said(_scene.Lease.Look(Cool)), Is.EqualTo((WatchState.NotAllowed, WatchReason.NotRenewed)));
    }

    /// <summary>
    /// The lease does one thing at a time: a program that asks waits for the Eye's look, the look for one who asks, and
    /// a reading of the sensors for the look.
    /// </summary>
    [TestCase("look", "ask")]
    [TestCase("ask", "look")]
    [TestCase("look", "read")]
    public void WhileOneCallGoesOn_TheOtherWaits(string first, string second)
    {
        using var clock = new HeldClock();
        var lease = new WatchLease(clock);
        lease.Renew();
        var calls = new Dictionary<string, Action>
        {
            ["look"] = () => lease.Look(Cool),
            ["ask"] = () => lease.Renew(),
            ["read"] = () => lease.Read(new(null, null, [], [], []), heatMovements: 0)
        };

        Assert.That(clock.MakesWait(calls[first], calls[second]), Is.True);
    }
}
