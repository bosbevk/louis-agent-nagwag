using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.LookingOn;

/// <summary>
/// A look that misses somebody for the first time, beside the rest of the watching: no line takes them for gone, it is
/// no failed look, and the look that follows it is paid for as any other.
/// </summary>
public sealed class MissedOnceTests
{
    /// <summary>
    /// The short line after a look says what it saw. When it missed the only one there, that is that it can't tell and
    /// never nobody, and when it missed one of two it names no one, or the other would seem to be gone.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task TheLineAfterALook_NeverTakesThemForGone(bool wereTwo)
    {
        await using var visit = new FollowRig(most: Often);
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        var missed = wereTwo ? FollowRig.AMan(like: 1) : FollowRig.Nobody;
        visit.ShowInTurn(Say(wereTwo ? FollowRig.TwoPeople() : FollowRig.AMan()), Say(missed));

        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Rig.Signs.Count > 0, "The line after the look");

        var sign = visit.Rig.Signs.Single();
        Assert.That((sign.Kind, sign.People, sign.Who.Count),
            Is.EqualTo((SignKind.StillLooking, wereTwo ? PeopleSeen.One : PeopleSeen.CannotTell, 0)));
    }

    /// <summary>
    /// The sensors go quiet right after it. The person reads who was there in the photo before, and not that nobody
    /// was in the last one.
    /// </summary>
    [Test]
    public async Task QuietSensorsAfterIt_SayWhoWasThereBefore()
    {
        await using var visit = new FollowRig();
        visit.Rig.Watch.Hear(SensorsNow.PartlyOut);
        // The last look can't tell, so he is still missed when the sensors go quiet.
        visit.ShowInTurn(Say(FollowRig.AMan()), Say(FollowRig.Nobody), Say(FollowRig.TooDark));
        await visit.LookAsync();
        visit.Rig.MoveAfterSeconds(3);
        await visit.UntilEndedAsync("nothing new", 3);

        visit.Rig.Watch.Hear(SensorsNow.Nothing);

        var sign = visit.Rig.Signs.Single();
        Assert.That((sign.Kind, sign.People, sign.Who.Count),
            Is.EqualTo((SignKind.SensorsQuiet, PeopleSeen.One, 1)));
    }

    /// <summary>Nobody reads that it couldn't look, and the look after it doesn't rest as after a failure.</summary>
    [Test]
    public async Task ItIsNoFailedLook()
    {
        await using var visit = new FollowRig(most: Often);
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        visit.ShowInTurn(Say(FollowRig.AMan()), Say(FollowRig.Nobody));

        visit.Rig.Move();
        // The clock stands still, so a look that rested first would never come.
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 3, "The look after it");

        Assert.That(visit.Rig.Told, Has.All.Matches<AwakeNews>(news => news.Why is null));
        Assert.That(visit.Rig.Signs, Has.None.Matches<SignOfLife>(sign => sign.Kind is SignKind.StillCannotSee));
    }

    /// <summary>
    /// The look that no sensor asked for counts against the day as any other: with money for two there is none, and
    /// with money for three it is the last.
    /// </summary>
    [TestCase(2)]
    [TestCase(3)]
    public async Task TheLookAfterIt_CountsAgainstTheDaysMost(int affordable)
    {
        await using var visit = new FollowRig(most: WakeLimits.Default with { DayDollars = affordable });
        visit.Rig.TurnCost = 1;
        visit.Rig.Watch.Hear(SensorsNow.PartlyOut);
        visit.Show(FollowRig.AMan());
        await visit.LookAsync();
        visit.Show(FollowRig.Nobody);
        visit.Rig.MoveAfterSeconds(3);
        await visit.UntilEndedAsync("nothing new", affordable);
        visit.Rig.MoveAfterSeconds(3);
        await visit.Rig.UntilAsync(() => visit.Rig.Told.Any(news => news.Why is NoLook.DayFull),
            "That the day's most is reached");

        Assert.That(visit.Camera.Stills, Has.Count.EqualTo(affordable));
    }

    /// <summary>Limits with which a line may follow each look.</summary>
    private static WakeLimits Often { get; } =
        WakeLimits.Default with { StillLookingEvery = TimeSpan.Zero, StillTryingEvery = TimeSpan.Zero };

    private static Func<Task<string>> Say(string reading) => () => Task.FromResult(reading);
}
