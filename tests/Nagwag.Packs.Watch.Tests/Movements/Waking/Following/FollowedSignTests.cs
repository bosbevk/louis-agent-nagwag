using Nagwag.Packs.Watch.Movements.Waking;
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

    /// <summary>A look that told who came says nothing of what it saw beside that; the next one does.</summary>
    [Test]
    public async Task ALookThatToldSomething_SaysNoMoreOfWhatItSaw()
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

        Assert.That((besideItsLine, visit.Rig.Signs.Count, visit.Steps.Count), Is.EqualTo((0, 1, 1)));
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
