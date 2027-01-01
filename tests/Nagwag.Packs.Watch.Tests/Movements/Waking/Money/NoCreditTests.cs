using System.Net;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets;
using Nagwag.Packs.Watch.Tests.Photos.Asking;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Money;

/// <summary>
/// The model's provider has no credit left or its spending limit is reached, which alone stops the looking for money.
/// </summary>
public sealed class NoCreditTests
{
    /// <summary>A turn's time that no other wait here has, so a rest of a minute is told from it.</summary>
    private static readonly WakeLimits Limits = WakeLimits.Default with { TurnTime = TimeSpan.FromSeconds(50) };

    private static HttpRequestException NoMoney => new(null, null, HttpStatusCode.PaymentRequired);

    /// <summary>
    /// It says so once, shows the sensors' lines and tries again each minute. A try whose photo never came, or that the
    /// model failed, doesn't show that there is credit, and an answer does.
    /// </summary>
    [Test]
    public async Task AnOrdinaryLook_SaysItOnce_AndOnlyAnAnswerSaysItIsBack()
    {
        await using var visit = new FollowRig(most: Limits);
        visit.Fail(NoMoney);
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        visit.Rig.Move();
        await UntilRestAsync(visit, 1);
        visit.Rig.MoveAfterSeconds(23);
        // Were the time moved on before the rest of the minute is set, it would begin too late. No other wait is 37 s.
        await visit.Rig.UntilLookIsSetAsync(37);
        var shown = visit.Rig.Shown.Count;
        visit.Rig.Clock.Advance(WakeLimits.AfterNoCredit);
        await UntilRestAsync(visit, 2);
        var asks = visit.Reader.Asks.Count;

        visit.Camera.Refusals.Enqueue(StagedCamera.RefusalWith(ToolRefusal.StateChanged));
        visit.Rig.Clock.Advance(WakeLimits.AfterNoCredit);
        await UntilRestAsync(visit, 3);
        visit.Fail(new HttpRequestException(null, null, HttpStatusCode.InternalServerError));
        visit.Rig.Clock.Advance(WakeLimits.AfterNoCredit);
        await UntilRestAsync(visit, 4);
        var before = visit.Rig.Told.Select(news => news.Why).ToList();

        visit.Show(FollowRig.Nobody);
        visit.Rig.Clock.Advance(WakeLimits.AfterNoCredit);
        await visit.Rig.UntilAsync(() => visit.Rig.Told.Any(news => news.Why is NoLook.CreditBack), "That it is back");

        Assert.Multiple(() =>
        {
            Assert.That((asks, shown), Is.EqualTo((2, 2)));
            Assert.That(before.Count(why => why is NoLook.NoCredit), Is.EqualTo(1));
            Assert.That(before, Does.Not.Contain(NoLook.CreditBack));
        });
    }

    /// <summary>
    /// With sensors that notice something for a moment only, again and again, the provider is still asked no more than
    /// once a minute, and each movement has the sensors' line.
    /// </summary>
    [Test]
    public async Task ManyMovements_AskTheProviderOnceAMinute()
    {
        await using var visit = new FollowRig(most: Limits);
        visit.Fail(NoMoney);
        visit.Rig.Move();
        await visit.Rig.UntilToldAsync(1);
        for (var movement = 1; movement <= 5; movement++)
        {
            visit.Rig.MoveAfterSeconds(5);
            await Task.Delay(TimeSpan.FromMilliseconds(50));
        }

        var asks = visit.Reader.Asks.Count;
        visit.Rig.Clock.Advance(WakeLimits.AfterNoCredit);
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 2, "The next try");

        Assert.That((asks, visit.Rig.Shown.Count, visit.Rig.Told.Count), Is.EqualTo((1, 6, 1)));
    }

    /// <summary>
    /// Each new visit has it said once more at its first try, with when it began, and the visit's later tries say
    /// nothing. Once it was back, it begins afresh.
    /// </summary>
    [Test]
    public async Task EachNewVisit_HearsItOnceMore_WithWhenItBegan()
    {
        await using var visit = new FollowRig(most: Limits);
        visit.Fail(NoMoney);
        var began = visit.Rig.Move();
        await visit.Rig.UntilToldAsync(1);
        for (var next = 1; next <= 2; next++)
        {
            visit.Rig.MoveAfter(minutes: 30);
            await visit.Rig.UntilToldAsync(next + 1);
            var asks = 1 + 2 * next;
            await MoveUntilAsync(() => visit.Reader.Asks.Count == asks, $"Try {asks}");
        }

        visit.Show(FollowRig.Nobody);
        await MoveUntilAsync(() => visit.Rig.Told.Count == 4, "That it is back");
        visit.Fail(NoMoney);
        await MoveUntilAsync(() => visit.Rig.Told.Count == 5, "That there is none again");

        Assert.That(visit.Rig.Told.Select(news => (news.Why, news.Since)), Is.EqualTo(new (NoLook?, DateTimeOffset?)[]
        {
            (NoLook.NoCredit, null), (NoLook.NoCredit, began), (NoLook.NoCredit, began), (NoLook.CreditBack, null),
            (NoLook.NoCredit, null)
        }));

        /// <summary>
        /// Something moves in the same visit, and the time goes by in small steps until this has come, since the rest
        /// before the next try may be set only after the move.
        /// </summary>
        Task MoveUntilAsync(Func<bool> hasCome, string what)
        {
            visit.Rig.Move();
            return visit.Rig.UntilAsync(() =>
            {
                if (hasCome()) return true;
                visit.Rig.Clock.Advance(TimeSpan.FromSeconds(5));
                return false;
            }, what);
        }
    }

    /// <summary>In a visit that goes on and on it is said again once an hour, and never sooner.</summary>
    [Test]
    public async Task WithinAVisit_ItIsSaidAgainOnceAnHour()
    {
        await using var visit = new FollowRig(most: Limits);
        visit.Fail(NoMoney);
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        var began = visit.Rig.Move();
        await UntilRestAsync(visit, 1);
        await PassAsync(minutes: 59, from: 1);
        var before = visit.Rig.Told.Count;
        await PassAsync(minutes: 60, from: 60);

        Assert.That(before, Is.EqualTo(1));
        Assert.That(visit.Rig.Told.Select(news => news.Since), Is.EqualTo(new DateTimeOffset?[] { null, began }));

        /// <summary>One try a minute, until this many minutes after the first of these.</summary>
        async Task PassAsync(int minutes, int from)
        {
            for (var rest = from; rest < from + minutes; rest++)
            {
                visit.Rig.Clock.Advance(WakeLimits.AfterNoCredit);
                await UntilRestAsync(visit, rest + 1);
            }
        }
    }

    /// <summary>In quiet nobody hears of it, and the first new visit after it says so again.</summary>
    [Test]
    public async Task InQuiet_NothingIsSaidOfIt()
    {
        await using var visit = new FollowRig(most: Limits);
        visit.Fail(NoMoney);
        var began = visit.Rig.Move();
        await visit.Rig.UntilToldAsync(1);
        visit.Rig.Watch.SetQuiet(true);
        visit.Rig.MoveAfter(minutes: 90);
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        var inQuiet = visit.Rig.Told.Count;
        visit.Rig.Watch.SetQuiet(false);
        visit.Rig.MoveAfter(minutes: 30);
        await visit.Rig.UntilToldAsync(2);

        Assert.That((inQuiet, visit.Rig.Told[1].Since), Is.EqualTo((1, (DateTimeOffset?)began)));
    }

    /// <summary>
    /// A packet the provider turns down ends its burst and nothing else: the person hears nothing, whoever moves next
    /// is looked at at once, and only that look says whether there is no credit. No burst follows until a look was
    /// answered.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ARefusedPacket_StopsTheBurstsAlone_AndTheNextLookDecides(bool lookToo)
    {
        await using var rig = new PacketBurstRig(checkpoints: 8, turnSeconds: 50);
        var visit = rig.Follow;
        visit.ShowInTurn(() => Task.FromResult(FollowRig.Nobody), Refuse,
            lookToo ? Refuse : () => Task.FromResult(FollowRig.Nobody),
            () => Task.FromResult(FollowRig.Nobody), () => Task.FromResult(FollowRig.Nobody));
        await rig.MoveAsync();
        await rig.PassAsync(6);
        await rig.UntilEndedAsync();
        await rig.UntilBackAsync();
        await Task.Delay(TimeSpan.FromMilliseconds(50));
        var toldByThePacket = visit.Rig.Told.Count;

        visit.Rig.MoveAfterSeconds(3);
        await rig.UntilAskedAsync(3);
        if (lookToo)
        {
            await UntilRestAsync(visit, 1);
            visit.Rig.Clock.Advance(WakeLimits.AfterNoCredit);
            await visit.Rig.UntilAsync(() => visit.Rig.Told.Any(news => news.Why is NoLook.CreditBack),
                "That it is back");
        }

        var looks = lookToo ? 3 : 2;
        await visit.Rig.UntilAsync(
            () => visit.Rig.Clock.CountSet(TimeSpan.FromSeconds(PacketBurstRig.LaterSeconds)) >= 2,
            "The answered look");
        var asks = visit.Camera.Asks;
        visit.Rig.MoveAfterSeconds(3);
        await visit.Camera.UntilAsync(() => visit.Camera.Asks > asks + 1, "The stills of the next burst");

        Assert.Multiple(() =>
        {
            Assert.That(toldByThePacket, Is.Zero);
            Assert.That(asks, Is.EqualTo(7 + looks), "seven stills, and the looks after which no burst came");
            Assert.That(visit.Rig.Told.Select(news => news.Why), Is.EqualTo(lookToo
                ? new NoLook?[] { NoLook.NoCredit, NoLook.CreditBack }
                : []));
        });

        /// <summary>The provider turns the request down.</summary>
        static Task<string> Refuse() => Task.FromException<string>(NoMoney);
    }

    /// <summary>Waits until this many looks were each followed by the rest of a minute.</summary>
    private static Task UntilRestAsync(FollowRig visit, int times) => visit.Rig.UntilAsync(
        () => visit.Rig.Clock.CountSet(WakeLimits.AfterNoCredit) >= times, $"Rest {times}");
}
