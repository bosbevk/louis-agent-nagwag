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
            [new SentPhoto(1, earlier), new SentPhoto(2, newest)], judge.Visit, CancellationToken.None),
            SpotLimits.PacketWaits);
        rig.Follow.Rig.Clock.Advance(Takes);
        await rig.Follow.Rig.UntilAsync(() => rig.Book.FindDone(newest) is not null, "The late look");
        var verdict = judge.Judge(finds, ModelOpinion.Of(SeesNobody with { Count = 1 }), _ => { },
            CancellationToken.None).Verdict;

        Assert.That((verdict.Finder, verdict.Verdict), Is.EqualTo((SpotterSaid.Person, PersonVerdict.Person)));
    }

    /// <summary>
    /// The finder had time for every second photo of a packet as they came. It looks at the others before the packet
    /// is judged, so whoever is only in one of those has a close-up, and "nobody" is said of all six.
    /// </summary>
    [TestCase(false, SpotterSaid.None, 0)]
    [TestCase(true, SpotterSaid.Person, 2)]
    public async Task APacket_IsSeenWhole(bool isInTheOthers, SpotterSaid said, int closeUps)
    {
        await using var rig = new JudgeRig();
        var judge = rig.Follow.Story.Judge!;
        var photos = Enumerable.Range(1, 6).Select(number => Photo(rig, number)).ToList();
        foreach (var seen in photos.Where(photo => photo.CaptureSequence % 2 == 0))
            await rig.Book.LookAsync(seen, CancellationToken.None);

        rig.Finder.Boxes = isInTheOthers ? [JudgeRig.Person] : [];
        var finds = await judge.FindInPacketAsync(Packet(photos), judge.Visit, CancellationToken.None);

        Assert.That(finds.Finder.Said, Is.EqualTo(said));
        Assert.That(finds.CloseUps, Has.Count.EqualTo(closeUps));
        Assert.That(rig.Finder.Asked, Is.EqualTo(new long[] { 2, 4, 6, 1, 3, 5 }), "each of them once");
    }

    /// <summary>A look's photo waits behind the one the finder is at, and never behind the rest of a packet.</summary>
    [Test]
    public async Task ALooksPhoto_GoesBeforeTheRestOfAPacket()
    {
        await using var rig = new JudgeRig();
        rig.Finder.TakesToLook = TimeSpan.FromSeconds(0.3);
        var judge = rig.Follow.Story.Judge!;
        var photos = Enumerable.Range(1, 6).Select(number => Photo(rig, number)).ToList();

        var packet = judge.FindInPacketAsync(Packet(photos), judge.Visit, CancellationToken.None);
        await rig.Follow.Rig.UntilAsync(() => rig.Finder.Asked.Count == 1, "The packet's newest photo");
        var look = judge.FindAsync(Photo(rig, 7), CancellationToken.None);
        await rig.Follow.Rig.UntilAsync(() =>
        {
            rig.Follow.Rig.Clock.Advance(TimeSpan.FromSeconds(0.1));
            return packet.IsCompleted && look.IsCompleted;
        }, "The packet and the look");

        Assert.That(rig.Finder.Asked.Take(2), Is.EqualTo(new long[] { 6, 7 }));
        Assert.That((await look).Finder.Said, Is.EqualTo(SpotterSaid.None));
    }

    /// <summary>A finder too slow for the newest photo isn't given the older ones too, so the packet goes on.</summary>
    [Test]
    public async Task ASlowFinder_HoldsAPacketUpOnce()
    {
        await using var rig = new JudgeRig();
        rig.Finder.TakesToLook = Takes;
        var judge = rig.Follow.Story.Judge!;
        var photos = Enumerable.Range(1, 6).Select(number => Photo(rig, number)).ToList();

        var finds = await FindLateAsync(rig,
            judge.FindInPacketAsync(Packet(photos), judge.Visit, CancellationToken.None), SpotLimits.PacketWaits);

        Assert.That(finds.Finder.Said, Is.EqualTo(SpotterSaid.NotLooked));
        Assert.That(rig.Finder.Asked, Is.EqualTo(new[] { 6L }));
    }

    /// <summary>
    /// A verdict on an older photo is written down with that photo's time. Who is there stays as the newer one left it.
    /// </summary>
    [TestCase(true, PersonVerdict.Nobody, PersonVerdict.Person)]
    [TestCase(false, PersonVerdict.Maybe, PersonVerdict.Maybe)]
    public async Task AnOlderVerdict_IsWrittenDown_AndChangesNobody(bool isThere, PersonVerdict older,
        PersonVerdict next)
    {
        await using var rig = new JudgeRig();
        await JudgeAsync(rig, Photo(rig, 2), isThere ? 1 : 0, isFound: isThere);

        var late = await JudgeAsync(rig, Photo(rig, 1), isThere ? 0 : 1, isFound: false);
        var isOpen = rig.Follow.Story.Judge!.Maybes.HasOpen;
        var after = await JudgeAsync(rig, Photo(rig, 3), 1, isFound: false);

        Assert.That((late, isOpen, after), Is.EqualTo((older, false, next)));
        Assert.That(rig.Logged[1], Does.Contain("14:00:01"));
    }

    /// <summary>An Eye whose clock was set back gives newer photos an older time, and is still believed.</summary>
    [Test]
    public async Task AClockThatWasSetBack_MakesNoPhotoOlder()
    {
        await using var rig = new JudgeRig();
        await JudgeAsync(rig, Photo(rig, 1), 0, isFound: false);

        await JudgeAsync(rig, Photo(rig, 2) with { TakenAt = At(-60) }, 1, isFound: false);

        Assert.That(rig.Follow.Story.Judge!.Maybes.HasOpen, Is.True);
    }

    /// <summary>
    /// A packet that is read once its visit is over goes by what was found on its photos before, and counts for that
    /// visit alone. A photo nobody had time for is not looked at, and isn't one with nobody.
    /// </summary>
    [Test]
    public async Task APacketOfTheVisitBefore_CountsThereAlone()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        var (judge, seen) = (rig.Follow.Story.Judge!, Photo(rig, 1));
        var before = judge.Visit;
        await rig.Book.LookAsync(seen, CancellationToken.None);
        judge.BeginVisit();

        var found = await judge.FindInPacketAsync([new SentPhoto(1, seen)], before, CancellationToken.None);
        var missed = await judge.FindInPacketAsync([new SentPhoto(2, Photo(rig, 2))], before, CancellationToken.None);
        judge.Judge(found, ModelOpinion.Of(SeesNobody with { Count = 1 }), _ => { }, CancellationToken.None);
        judge.Judge(missed, ModelOpinion.NoAnswer, _ => { }, CancellationToken.None);

        Assert.That((found.Finder.Said, missed.Finder.Said), Is.EqualTo((SpotterSaid.Person, SpotterSaid.NotLooked)));
        Assert.That(rig.Finder.Asked, Is.EqualTo(new[] { 1L }), "a photo of before took the finder's time");
        Assert.That(await JudgeAsync(rig, Photo(rig, 3), 1, isFound: false), Is.EqualTo(PersonVerdict.Maybe));
    }

    /// <summary>The verdict on a look's photo in which the model counts this many.</summary>
    private static async Task<PersonVerdict?> JudgeAsync(JudgeRig rig, EyePhoto photo, int people, bool isFound)
    {
        rig.Finder.Boxes = isFound ? [JudgeRig.Person] : [];
        var judge = rig.Follow.Story.Judge!;
        var finds = await judge.FindAsync(photo, CancellationToken.None);
        return judge.Judge(finds, ModelOpinion.Of(SeesNobody with { Count = people }), _ => { },
            CancellationToken.None).Verdict.Verdict;
    }

    /// <summary>Lets the time pass that a question waits, while the finder still looks.</summary>
    private static async Task<PhotoFinds> FindLateAsync(JudgeRig rig, Task<PhotoFinds> finding, TimeSpan waits)
    {
        var clock = rig.Follow.Rig.Clock;
        await rig.Follow.Rig.UntilAsync(() => clock.Runs(waits) && clock.Runs(Takes), "The wait for the finder");
        clock.Advance(waits);
        return await finding.WaitAsync(TimeSpan.FromSeconds(5));
    }

    private static List<SentPhoto> Packet(IEnumerable<EyePhoto> photos) =>
        [.. photos.Select(photo => new SentPhoto(photo.CaptureSequence, photo))];

    private static EyePhoto Photo(JudgeRig rig, long number) =>
        new(rig.Follow.Camera.Still, "")
        {
            CaptureSequence = number,
            AskedAt = TimeSpan.FromSeconds(number).Ticks,
            TakenAt = At((int)number)
        };

    private static DateTimeOffset At(int second) =>
        new DateTimeOffset(2026, 12, 31, 14, 0, 0, TimeSpan.Zero).AddSeconds(second);
}
