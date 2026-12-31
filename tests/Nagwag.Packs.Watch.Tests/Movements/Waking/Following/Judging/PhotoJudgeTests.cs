using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

/// <summary>What was found too late for the question still counts for the verdict.</summary>
public sealed class PhotoJudgeTests
{
    private static readonly TimeSpan Takes = TimeSpan.FromSeconds(1.4);
    private static readonly DoingReading SeesNobody = new([], "", DoingSeen.Clear) { Count = 0 };

    /// <summary>A find that comes after the model's answer raises what was said first.</summary>
    [Test]
    public async Task AFindAfterTheAnswer_RaisesTheVerdict()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Finder.TakesToLook = Takes;
        var judge = rig.Follow.Story.Judge!;
        var raised = new TaskCompletionSource<WatchVerdict>();

        var finds = await FindLateAsync(rig, judge.FindAsync(Photo(rig, 1), CancellationToken.None),
            SpotLimits.Default.LookWaits);
        var first = judge.Judge(finds, ModelOpinion.Of(SeesNobody), raised.SetResult, CancellationToken.None);
        rig.Follow.Rig.Clock.Advance(Takes);
        var last = await raised.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That((first.Verdict.Verdict, last.Verdict), Is.EqualTo((PersonVerdict.Nobody, PersonVerdict.Maybe)));
    }

    /// <summary>Whoever was found on an earlier photo isn't lost to a late look that finds nobody.</summary>
    [Test]
    public async Task ALateLastPhoto_KeepsWhatTheEarlierOnesShow()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        var judge = rig.Follow.Story.Judge!;
        var (earlier, newest) = (Photo(rig, 1), Photo(rig, 2));
        await rig.Book.LookAsync(earlier, CancellationToken.None);
        (rig.Finder.Boxes, rig.Finder.TakesToLook) = ([], Takes);

        var finds = await FindLateAsync(rig, judge.FindInPacketAsync(
            [new SentPhoto(1, earlier), new SentPhoto(2, newest)], CancellationToken.None), SpotLimits.PacketWaits);
        rig.Follow.Rig.Clock.Advance(Takes);
        await rig.Follow.Rig.UntilAsync(() => rig.Book.FindDone(newest) is not null, "The late look");
        var verdict = judge.Judge(finds, ModelOpinion.Of(SeesNobody with { Count = 1 }), _ => { },
            CancellationToken.None).Verdict;

        Assert.That((verdict.Finder, verdict.Verdict), Is.EqualTo((SpotterSaid.Person, PersonVerdict.Person)));
    }

    /// <summary>Lets the time pass that a question waits, while the finder still looks.</summary>
    private static async Task<PhotoFinds> FindLateAsync(JudgeRig rig, Task<PhotoFinds> finding, TimeSpan waits)
    {
        var clock = rig.Follow.Rig.Clock;
        await rig.Follow.Rig.UntilAsync(() => clock.Runs(waits) && clock.Runs(Takes), "The wait for the finder");
        clock.Advance(waits);
        return await finding.WaitAsync(TimeSpan.FromSeconds(5));
    }

    private static EyePhoto Photo(JudgeRig rig, long number) =>
        new(rig.Follow.Camera.Still, "") { CaptureSequence = number };
}
