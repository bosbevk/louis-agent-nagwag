using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.LookingOn;

/// <summary>
/// Once the sensors go quiet, whoever was in the last photo is looked for again, and only that photo says whether they
/// are still there or gone.
/// </summary>
public sealed class LastLookTests
{
    private const string Told = "the program told what happened";

    private static readonly TimeSpan Between = TimeSpan.FromSeconds(30);

    private static readonly WakeLimits Limits = WakeLimits.Default with
    {
        NextLookAfter = Between,
        HandsEvery = TimeSpan.Zero
    };

    /// <summary>They left before the sensors went quiet, so they are gone, and later it is quiet again.</summary>
    [Test]
    public async Task WhoeverIsGoneByThen_IsToldOfAsGone()
    {
        await using var visit = await SeeSomebodyAsync();
        visit.Show(FollowRig.Nobody);
        visit.Rig.Watch.Hear(SensorsNow.Nothing);
        await visit.UntilEndedAsync(Told, 2);
        await visit.Rig.UntilAsync(() => visit.Rig.Clock.Runs(visit.Rig.Limits.QuietAgainAfter), "The wait");
        visit.Rig.Clock.Advance(visit.Rig.Limits.QuietAgainAfter);

        Assert.That(visit.Steps[^1], Is.EqualTo("They are gone. I didn't see which way they went."));
        Assert.That(visit.Rig.Signs.Select(sign => sign.Kind), Is.EqualTo(new[] { SignKind.QuietAgain }));
        Assert.That(visit.Reader.Asks, Has.Count.EqualTo(2));
    }

    /// <summary>They are in that photo too, so it is said of that one, and nobody looks a third time.</summary>
    [Test]
    public async Task WhoeverIsStillInIt_IsToldToBeThere()
    {
        await using var visit = await SeeSomebodyAsync();
        visit.Rig.Clock.Advance(TimeSpan.FromSeconds(4));
        var quietAt = visit.Rig.Clock.GetUtcNow();
        visit.Show(FollowRig.AMan(like: 1));
        visit.Rig.Watch.Hear(SensorsNow.Nothing);
        await visit.Rig.UntilAsync(() => visit.Rig.Signs.Count > 0, "The line");
        visit.Rig.Clock.Advance(visit.Rig.Limits.QuietAgainAfter);

        var sign = visit.Rig.Signs.Single();
        Assert.That((sign.Kind, sign.PhotoAt >= quietAt), Is.EqualTo((SignKind.StillThere, true)));
        Assert.That(visit.Reader.Asks, Has.Count.EqualTo(2));
    }

    /// <summary>
    /// When nobody can make the photo out it is tried three times, and then nothing says that they are still there.
    /// </summary>
    [Test]
    public async Task APhotoThatCannotTell_IsTriedThreeTimes()
    {
        await using var visit = await SeeSomebodyAsync();
        // The look that showed somebody has such a line too.
        var ends = visit.CountEnds("nothing new");
        visit.Show(FollowRig.TooDark);
        visit.Rig.Watch.Hear(SensorsNow.Nothing);
        await visit.UntilEndedAsync("nothing new", ends + 3);
        visit.Rig.Clock.Advance(visit.Rig.Limits.QuietAgainAfter);

        Assert.That(visit.Rig.Signs, Is.Empty);
        Assert.That(visit.Reader.Asks, Has.Count.EqualTo(4));
    }

    /// <summary>The person asked for quiet, so nobody looks.</summary>
    [Test]
    public async Task InQuiet_NobodyLooks()
    {
        await using var visit = await SeeSomebodyAsync();
        visit.Rig.Watch.SetQuiet(true);
        visit.Rig.Watch.Hear(SensorsNow.Nothing);
        await visit.Rig.Watch.DisposeAsync();

        Assert.That(visit.Reader.Asks, Has.Count.EqualTo(1));
    }

    /// <summary>A visit whose first look showed somebody, while the sensors still notice something.</summary>
    private static async Task<FollowRig> SeeSomebodyAsync()
    {
        var visit = new FollowRig(most: Limits);
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        visit.Show(FollowRig.AMan());
        await visit.LookAsync(Told);
        await visit.Rig.UntilAsync(() => visit.Rig.Clock.CountSet(Between) >= 1, "The wait after the look");
        return visit;
    }
}
