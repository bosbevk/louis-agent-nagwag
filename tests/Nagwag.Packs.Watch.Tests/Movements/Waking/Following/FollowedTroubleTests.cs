using System.Net;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Words;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following;

/// <summary>What goes wrong while a visit is followed: the looking goes on, and the person hears it.</summary>
public sealed class FollowedTroubleTests
{
    /// <summary>An AI that takes no notice of its end is left behind at its turn's time, and looks go on.</summary>
    [Test]
    public async Task AnAiThatNeverEnds_KeepsNoLaterLookWaiting()
    {
        await using var visit = new FollowRig();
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
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 3, "The third look");

        Assert.That(visit.Camera.Stills, Has.Count.EqualTo(3));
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
