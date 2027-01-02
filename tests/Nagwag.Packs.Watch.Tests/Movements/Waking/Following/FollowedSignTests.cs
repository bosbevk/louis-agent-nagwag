using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following;

/// <summary>
/// The program's own lines of a followed visit are lines of the watchman's: their look says nothing more, and they end
/// a silence.
/// </summary>
public sealed class FollowedSignTests
{
    private const string Told = "the program told what happened";

    private static readonly TimeSpan Between = TimeSpan.FromSeconds(30);

    private static readonly WakeLimits Limits = WakeLimits.Default with { NextLookAfter = Between };

    /// <summary>
    /// A look that told who came says nothing of what it saw beside that. That they are still there half a minute later
    /// is no news either, while a sensor notices them.
    /// </summary>
    [Test]
    public async Task WhoeverIsStillThere_IsNoLineWhileASensorNotices()
    {
        await using var visit = new FollowRig(most: Limits);
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        visit.Show(FollowRig.AMan());
        await visit.LookAsync(Told);
        await UntilNextIsSetAsync(visit, 1);
        var besideItsLine = visit.Rig.Signs.Count;

        visit.Show(FollowRig.AMan(like: 1));
        visit.Rig.Clock.Advance(Between);
        await UntilNextIsSetAsync(visit, 2);

        Assert.That((besideItsLine, visit.Rig.Signs.Count, visit.Steps.Count), Is.EqualTo((0, 0, 1)));
    }

    /// <summary>Somebody who stays when the sensors go quiet is told once, and never that it is quiet.</summary>
    [Test]
    public async Task WhoeverStaysAsTheSensorsGoQuiet_IsToldOnce()
    {
        await using var visit = new FollowRig(most: Limits);
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        visit.Show(FollowRig.AMan());
        await visit.LookAsync(Told);
        await UntilNextIsSetAsync(visit, 1);
        visit.Rig.Clock.Advance(TimeSpan.FromSeconds(4));
        visit.Show(FollowRig.AMan(like: 1));
        visit.Rig.Watch.Hear(SensorsNow.Nothing);
        await visit.Rig.UntilAsync(() => visit.Rig.Signs.Count > 0, "The line");
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        visit.Rig.Watch.Hear(SensorsNow.Nothing);
        visit.Rig.Clock.Advance(visit.Rig.Limits.QuietAgainAfter);

        Assert.That(visit.Rig.Signs.Select(sign => (sign.Kind, sign.Words)), Is.EqualTo(new[]
        {
            (SignKind.StillThere, "They are still there, sitting on the left.")
        }));
    }

    /// <summary>
    /// That it is quiet again comes five minutes after they were told of as gone, once, and only while no sensor
    /// notices anything.
    /// </summary>
    [Test]
    public async Task FiveMinutesAfterTheyWent_ItIsQuietAgainOnce()
    {
        await using var visit = new FollowRig();
        visit.Show(FollowRig.AMan());
        await visit.LookAsync(Told);
        visit.Show(FollowRig.Nobody);
        await visit.LookAsync();
        // A look that misses somebody is followed by another by itself.
        await visit.UntilEndedAsync(Told, 2);
        await visit.Rig.UntilAsync(() => visit.Rig.Clock.Runs(visit.Rig.Limits.QuietAgainAfter), "The wait");
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        visit.Rig.Clock.Advance(visit.Rig.Limits.QuietAgainAfter);
        var whileNoticing = visit.Rig.Signs.Count;
        visit.Rig.Watch.Hear(SensorsNow.Nothing);
        visit.Rig.Watch.Hear(SensorsNow.Nothing);

        Assert.That((whileNoticing, visit.Rig.Signs.Select(sign => sign.Kind).ToArray()),
            Is.EqualTo((0, new[] { SignKind.QuietAgain })).UsingPropertiesComparer());
    }

    /// <summary>Whoever comes back in that time, or a photo nobody can make out, puts it off.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task SomebodyBackOrNoClearPhoto_PutsItOff(bool comesBack)
    {
        await using var visit = new FollowRig();
        visit.Show(FollowRig.AMan());
        await visit.LookAsync(Told);
        visit.Show(FollowRig.Nobody);
        await visit.LookAsync();
        // A look that misses somebody is followed by another by itself.
        await visit.UntilEndedAsync(Told, 2);
        await visit.Rig.UntilAsync(() => visit.Rig.Clock.Runs(visit.Rig.Limits.QuietAgainAfter), "The wait");
        visit.Show(comesBack ? FollowRig.AMan() : FollowRig.TooDark);
        visit.Rig.MoveAfterSeconds(3);
        await visit.Rig.UntilAsync(() => !visit.Rig.Clock.Runs(visit.Rig.Limits.QuietAgainAfter),
            "The end of the wait");
        visit.Rig.Watch.Hear(SensorsNow.Nothing);
        visit.Rig.Clock.Advance(visit.Rig.Limits.QuietAgainAfter);

        Assert.That(visit.Rig.Signs.Select(sign => sign.Kind), Has.None.EqualTo(SignKind.QuietAgain));
    }

    /// <summary>The longest silence of a visit ends at the program's line.</summary>
    [Test]
    public async Task TheProgramsLine_EndsASilence()
    {
        var visit = new FollowRig(most: Limits);
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        // With the three seconds until something moves, the line comes after 40 s.
        visit.Rig.Clock.Advance(TimeSpan.FromSeconds(37));
        visit.Show(FollowRig.AMan());
        await visit.LookAsync(Told);
        await UntilNextIsSetAsync(visit, 1);
        visit.Rig.Clock.Advance(TimeSpan.FromSeconds(10));
        await visit.DisposeAsync();

        Assert.That(visit.Rig.Log.Lines.Select(line => line.Text),
            Has.Some.EqualTo("A visit ended. The longest the person saw no line while a sensor noticed something was " +
                             "40000 ms."));
    }

    /// <summary>Waits until this many looks have ended and set the wait for the next one.</summary>
    private static Task UntilNextIsSetAsync(FollowRig visit, int looks) =>
        visit.Rig.UntilAsync(() => visit.Rig.Clock.CountSet(Between) >= looks, $"The wait after look {looks}");
}
