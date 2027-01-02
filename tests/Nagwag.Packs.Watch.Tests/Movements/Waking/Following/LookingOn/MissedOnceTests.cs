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
    /// The short line after a look that missed the only one there says that it can't tell, and never that nobody is.
    /// </summary>
    [Test]
    public async Task TheLineAfterALook_NeverTakesThemForGone()
    {
        await using var visit = new FollowRig(most: Often);
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        visit.ShowInTurn(Say(FollowRig.AMan()), Say(FollowRig.Nobody));

        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Rig.Signs.Count > 0, "The line after the look");

        var sign = visit.Rig.Signs.Single();
        Assert.That((sign.Kind, sign.People, sign.Who.Count),
            Is.EqualTo((SignKind.StillLooking, PeopleSeen.CannotTell, 0)));
    }

    /// <summary>
    /// When it missed one of two, no line says that the other is still there, or this one would seem to be gone.
    /// </summary>
    [Test]
    public async Task ALookThatMissedOneOfTwo_SaysNothingOfTheOther()
    {
        await using var visit = new FollowRig(most: Often);
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        visit.ShowInTurn(Say(FollowRig.TwoPeople()), Say(FollowRig.AMan(like: 1)));

        visit.Rig.Move();
        // The third look begins once the second has said all it had to say.
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 3, "The look after it");

        Assert.That(visit.Rig.Signs, Is.Empty);
    }

    /// <summary>
    /// The sensors go quiet right after it, and the last photo can't tell. Nothing says that they are there, and
    /// nothing that it is quiet.
    /// </summary>
    [Test]
    public async Task QuietSensorsAfterIt_SayNothingOfThem()
    {
        await using var visit = new FollowRig();
        visit.Rig.Watch.Hear(SensorsNow.PartlyOut);
        // The last look can't tell, so he is still missed when the sensors go quiet.
        visit.ShowInTurn(Say(FollowRig.AMan()), Say(FollowRig.Nobody), Say(FollowRig.TooDark));
        await visit.LookAsync();
        visit.Rig.MoveAfterSeconds(3);
        await visit.UntilEndedAsync("nothing new", 3);

        visit.Rig.Watch.Hear(SensorsNow.Nothing);
        visit.Rig.Clock.Advance(visit.Rig.Limits.QuietAgainAfter);

        Assert.That(visit.Rig.Signs, Is.Empty);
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

    /// <summary>Limits with which a line may follow each look.</summary>
    private static WakeLimits Often { get; } =
        WakeLimits.Default with { StillLookingEvery = TimeSpan.Zero, StillTryingEvery = TimeSpan.Zero };

    private static Func<Task<string>> Say(string reading) => () => Task.FromResult(reading);
}
