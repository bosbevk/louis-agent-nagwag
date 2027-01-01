using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Tests.Movements.Keeping;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Offering;

/// <summary>
/// Whether each line offers, and is kept with, the photo that shows what it says, however late it is told.
/// </summary>
public sealed class OwnPhotoTests
{
    private const string ManCame = "Somebody in a black hoodie is sitting on the left.";

    private static readonly TimeSpan Pace = TimeSpan.FromSeconds(3);

    /// <summary>Who came just before quiet is told of after it, by when a newer photo shows nobody.</summary>
    [Test]
    public async Task WhoCameBeforeQuiet_IsToldWithThePhotoTheyAreIn()
    {
        await using var visit = new FollowRig(wordsWithin: 6);
        visit.Show(FollowRig.AMan());
        visit.Rig.Model = (_, stop) => Task.Delay(Timeout.InfiniteTimeSpan, stop);
        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Rig.Calls.Count == 1, "The AI's turn");
        visit.Rig.Watch.SetQuiet(true);
        await visit.UntilEndedAsync("quiet was asked for", 1);
        visit.Rig.Watch.SetQuiet(false);
        visit.End(Finding.NothingNew, "");
        visit.Show(FollowRig.Nobody);
        visit.Rig.MoveAfterSeconds(3);
        // The second photo only misses them, and the third bears out that they went.
        await visit.Rig.UntilToldAsync(2);

        Assert.That(ListLines(visit), Is.EqualTo(((string, long?, long?)[])
        [
            (ManCame, 1, 1), ("They are gone. I didn't see which way they went.", 3, 3)
        ]));
    }

    /// <summary>
    /// Two answers come late: a newer photo is read and told of first, and then the AI's warning about the one before.
    /// </summary>
    [Test]
    public async Task TwoLooksAndLateWords_EachGoWithTheirOwnPhoto()
    {
        await using var visit = new FollowRig(wordsWithin: 6, most: WakeLimits.Default with { PhotoEvery = Pace });
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        var (said, read) = (new TaskCompletionSource(), new TaskCompletionSource());
        visit.ShowInTurn(() => Task.FromResult(FollowRig.AMan()), async () =>
        {
            await read.Task;
            return FollowRig.TwoPeople(man: 1);
        });
        visit.Rig.Model = async (_, stop) =>
        {
            await said.Task.WaitAsync(stop);
            visit.Rig.Turn.NoteAnswer("It looks like a crowbar.", stop);
            visit.Rig.Turn.TryConclude(Finding.SomethingNew, "Man 1 holds a crowbar.", stop);
        };
        visit.Rig.Move();
        await visit.PassTheWaitAsync();
        await visit.Rig.UntilToldAsync(1);
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 2, "The reading beside the turn");
        read.SetResult();
        await visit.Rig.UntilToldAsync(2);
        said.SetResult();
        await visit.Rig.UntilToldAsync(3);

        Assert.That(ListLines(visit), Is.EqualTo(((string, long?, long?)[])
        [
            (ManCame, 1, 1), ("Somebody else, in a black dress, is sitting and reading, on the right.", 2, 2),
            ("Man 1 holds a crowbar.", 1, 1)
        ]));
    }

    /// <summary>Each line with the camera's number of the photo it offers, and of the one it is kept with.</summary>
    private static (string Line, long? Offered, long? Kept)[] ListLines(FollowRig visit)
    {
        var disk = new NotedPhotos();
        var notes = new WatchNotes(visit.Rig.Clock) { Photos = visit.Rig.Offered, Keeper = disk };
        foreach (var (news, origin) in visit.Rig.Told.Zip(visit.Rig.Origins))
            notes.Add(origin, news.PhotoAt ?? visit.Rig.Clock.GetUtcNow(), news.Said ?? news.Steps ?? "");

        return
        [
            .. disk.Told.Select((line, at) => (line.Sentence, notes.FindPhoto(at + 1)?.Photo.CaptureSequence,
                line.Photo?.CaptureSequence))
        ];
    }
}
