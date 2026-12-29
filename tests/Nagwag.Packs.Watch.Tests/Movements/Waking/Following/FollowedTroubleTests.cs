using System.Net;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Words;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following;

/// <summary>What goes wrong while a visit is followed: it costs no more than it may, and the person hears it.</summary>
public sealed class FollowedTroubleTests
{
    /// <summary>
    /// An AI that takes no notice of its end is never free, also when the program's own look before it was done. Each
    /// such turn counts as the most one may cost, so the day's most is reached.
    /// </summary>
    [Test]
    public async Task AnAiThatNeverEnds_ReachesTheDaysMost()
    {
        await using var visit = new FollowRig(most: WakeLimits.Default with { DayDollars = 1, TurnDollars = 0.5m });
        visit.Rig.Model = (_, _) => new TaskCompletionSource().Task;
        for (var turn = 1; turn <= 2; turn++)
        {
            // Another place each time, so there is something to wake the AI for.
            visit.Show(FollowRig.AMan(posture: turn == 1 ? "sitting" : "standing", like: turn == 1 ? null : 1));
            visit.Rig.MoveAfterSeconds(20);
            await visit.Rig.UntilAsync(() => visit.Rig.Calls.Count == turn, $"Turn {turn}");
            visit.Rig.Clock.Advance(visit.Rig.Limits.TurnTime);
            await visit.UntilEndedAsync("nothing new", turn);
        }

        visit.Rig.MoveAfterSeconds(20);
        await visit.Rig.UntilAsync(() => visit.Rig.Told.Any(news => news.Why == NoLook.DayFull),
            "That the day's most is reached");

        Assert.That(visit.Camera.Stills, Has.Count.EqualTo(2), "nothing was looked at after it");
    }

    /// <summary>After a look that failed, that it sees again stands before who came.</summary>
    [Test]
    public async Task ThatItSeesAgain_ComesBeforeWhoCame()
    {
        await using var visit = new FollowRig();
        visit.Fail(new HttpRequestException(null, null, HttpStatusCode.InternalServerError));
        visit.Rig.Move();
        await visit.Rig.UntilToldAsync(1);
        visit.Show(FollowRig.AMan());
        await visit.LookAsync();

        Assert.That(visit.Rig.Told.Select(news => (news.Why, news.Steps is not null)),
            Is.EqualTo(((NoLook?, bool)[])[(NoLook.NotRead, false), (NoLook.SeesAgain, false), (null, true)]));
    }
}
