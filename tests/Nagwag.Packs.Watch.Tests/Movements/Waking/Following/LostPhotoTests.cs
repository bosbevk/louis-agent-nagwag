using System.Net;
using Nagwag.Packs.Watch.Movements.Waking.Missing;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following;

/// <summary>
/// A look the program makes by itself and that comes to nothing: it is made again, and the person reads one line.
/// </summary>
public sealed class LostPhotoTests
{
    /// <summary>
    /// The Eye took the photo and the line broke before it was here. With no sensor noticing anything any more, the
    /// next one is asked for a second later.
    /// </summary>
    [Test]
    public async Task APhotoLostOnTheWay_IsAskedForAgainAtOnce()
    {
        await using var visit = new FollowRig();
        visit.Camera.LosesPhotos = 1;
        visit.Show(FollowRig.AMan());
        visit.Rig.Watch.Hear(SensorsNow.Nothing);
        visit.Rig.Move();
        await visit.Rig.UntilToldAsync(1);
        await visit.Rig.UntilLookIsSetAsync(1);
        var failed = visit.Rig.Watch.Looking;
        visit.Rig.Clock.Advance(TimeSpan.FromSeconds(1));
        await visit.Rig.UntilToldAsync(3);
        await visit.UntilEndedAsync("nothing new", 1);

        // What the chat's AI is told of it, so it blames nothing else.
        Assert.That(failed, Is.EqualTo(new LookingState(null, EventPhotosRig.Began, NoLook.PhotoLost, true)));
        Assert.That(visit.Rig.Watch.Looking,
            Is.EqualTo(new LookingState(EventPhotosRig.Began.AddSeconds(1), null, null, false)));
        Assert.That(visit.Rig.Told.Select(news => (news.Why, news.TriesAgain, news.Steps is not null)),
            Is.EqualTo(((NoLook?, bool, bool)[])
                [(NoLook.PhotoLost, true, false), (NoLook.SeesAgain, false, false), (null, false, true)]));
    }

    /// <summary>
    /// The line hangs before the Eye answered the ask, so nobody knows of any photo, and the person hears no more than
    /// that. It looks again.
    /// </summary>
    [Test]
    public async Task AnEyeThatGivesNoAnswer_IsToldAsThat_AndNotAsAPhotoOrACamera()
    {
        await using var visit = new FollowRig();
        visit.Camera.HangsOnce = true;
        visit.Show(FollowRig.AMan());
        visit.Rig.Watch.Hear(SensorsNow.Nothing);
        visit.Rig.Move();
        await visit.Rig.UntilAsync(() =>
        {
            if (visit.Steps.Any(step => step is not null)) return true;
            visit.Rig.Clock.Advance(TimeSpan.FromMilliseconds(500));
            return false;
        }, "Who is in the next photo");

        var told = visit.Rig.Told[0];
        Assert.That((told.Why, told.TriesAgain), Is.EqualTo(((NoLook?)NoLook.NoAnswer, true)));
    }

    /// <summary>
    /// While every photo is lost it never gives up, asks about once a minute after the first tries, wakes no AI for it,
    /// and never says two things in one minute, whether or not the sensors go on noticing.
    /// </summary>
    [TestCase(false, 14)]
    [TestCase(true, 62)]
    public async Task WhileEveryPhotoIsLost_ItGoesOn_WithOneLineForEachFailure(bool isNoticing, int most)
    {
        var sensors = isNoticing ? SensorsNow.Notices : SensorsNow.Nothing;
        await using var visit = new FollowRig();
        var rig = visit.Rig;
        visit.Camera.LosesPhotos = int.MaxValue;
        rig.Watch.Hear(sensors);
        rig.Move();
        await rig.UntilToldAsync(1);
        var began = rig.Clock.GetUtcNow();
        for (var second = 0; second < 540; second++)
        {
            rig.Clock.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(TimeSpan.FromMilliseconds(2));
        }

        var said = rig.Signs.Select(sign => sign.At).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(rig.Told, Has.Count.EqualTo(1));
            Assert.That(rig.Calls, Is.Empty);
            Assert.That(visit.Camera.Stills, Has.Count.InRange(8, most));
            Assert.That(said.Zip(said.Prepend(began), (one, before) => one - before),
                Is.All.GreaterThanOrEqualTo(TimeSpan.FromSeconds(55)));
            Assert.That(said, isNoticing ? Is.Not.Empty : Is.Empty);
        });
    }

    /// <summary>
    /// One look failed, and from then on the AI only ever ends its turn. The next movement still gets its photo, and
    /// who is in it is told.
    /// </summary>
    [Test]
    public async Task AfterAFailedLook_AnAiThatOnlyEndsItsTurn_CostsNoPhoto()
    {
        await using var visit = new FollowRig();
        visit.Fail(new HttpRequestException(null, null, HttpStatusCode.InternalServerError));
        visit.Rig.Move();
        await visit.Rig.UntilToldAsync(1);

        visit.Show(FollowRig.AMan());
        visit.Rig.MoveAfterSeconds(3);
        // The failed look may end only after that, and its rest counts from then.
        await visit.Rig.UntilAsync(() =>
        {
            if (visit.Steps[^1] is not null) return true;
            visit.Rig.Clock.Advance(TimeSpan.FromMilliseconds(100));
            return false;
        }, "Who is in the next photo");

        Assert.That(visit.Camera.Stills, Has.Count.EqualTo(2));
        Assert.That(visit.Steps[^1], Is.Not.Null);
    }
}
