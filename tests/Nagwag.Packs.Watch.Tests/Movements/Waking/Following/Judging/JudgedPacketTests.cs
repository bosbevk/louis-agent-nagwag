using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Spotting.Verdicts;
using Nagwag.Packs.Watch.Tests.Reading.Doing;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

/// <summary>A question about a few photos goes by what was found on them, and waits only for its newest.</summary>
public sealed class JudgedPacketTests
{
    private static readonly DoingReading SeesOne = new([], "sits", DoingSeen.Clear) { Count = 1 };

    /// <summary>The newest photo's find goes along, with the number the model knows that photo by.</summary>
    [Test]
    public async Task TheCloseUp_NamesItsPhoto()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);

        var packet = await FindAsync(rig, DoingWay.Separate);

        Assert.That(packet.CloseUps.Single().Photo, Is.EqualTo(2));
        Assert.That(packet.Judge(SeesOne)!.Verdict, Is.EqualTo(PersonVerdict.Person));
        Assert.That(packet.Judge(null)!.Verdict, Is.EqualTo(PersonVerdict.Maybe), "no answer became nobody");
    }

    /// <summary>The whole photo beside a collage has no number, so no close-up is said to be from it.</summary>
    [Test]
    public async Task BesideACollage_TheNewestPhotoGivesNone()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);

        var packet = await FindAsync(rig, DoingWay.Collage);

        Assert.That(packet.CloseUps, Is.Empty);
        Assert.That(packet.Judge(SeesOne)!.Verdict, Is.EqualTo(PersonVerdict.Person));
    }

    /// <summary>A still that is taken for a packet is handed over at once, however long the finder takes.</summary>
    [Test]
    public async Task AHangingFinder_HoldsUpNoStill()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Finder.TakesToLook = TimeSpan.FromMinutes(5);
        rig.Finder.IgnoresStop = true;

        var guard = new PhotoAttempt(rig.Follow.Rig.Hold, () => false);
        var still = await rig.Follow.Story.TakePacketStillAsync(guard, CancellationToken.None)
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(still, Is.Not.Null);
        await rig.Follow.Rig.UntilAsync(() => rig.Finder.Asked.Count == 1, "The finder is asked beside it");
    }

    /// <summary>What the finder found for a question about photo 1 and the newest one.</summary>
    private static Task<JudgedPacket> FindAsync(JudgeRig rig, DoingWay way)
    {
        var newest = new EyePhoto(rig.Follow.Camera.Still, "") { CaptureSequence = 2 };
        return JudgedPacket.FindAsync(rig.Follow.Story, Questions.About(2, way), [], newest, CancellationToken.None);
    }
}
