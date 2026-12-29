using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following;
using Nagwag.Packs.Watch.Tests.Photos.Asking;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Taking;

/// <summary>
/// With a pace set, the Eye goes on taking photos while a model reads one or answers, and the newest is read and told
/// of beside the AI's own turn. With none, all is as it was: one photo, one reading, one answer.
/// </summary>
public sealed class LooksBesideTests
{
    private static readonly TimeSpan Pace = TimeSpan.FromSeconds(3);

    /// <summary>A reading that hangs keeps no photo waiting.</summary>
    [Test]
    public async Task WhileAPhotoIsRead_TheNextOnesAreTaken()
    {
        await using var visit = Follow(Pace);
        visit.ShowInTurn();
        visit.Rig.Move();
        await PassAsync(visit, photos: 1);
        await PassAsync(visit, photos: 2);
        await PassAsync(visit, photos: 3);

        Assert.That((visit.Reader.Asks.Count, visit.Story.Photos.ListLast(10).Count), Is.EqualTo((1, 4)));
    }

    /// <summary>As the program comes, no photo is taken while one is read.</summary>
    [Test]
    public async Task WithNoPaceSet_EachLookTakesItsOwn()
    {
        await using var visit = Follow(TimeSpan.Zero);
        visit.ShowInTurn();
        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 1, "The reading");
        visit.Rig.Clock.Advance(TimeSpan.FromSeconds(5));
        await Task.Delay(50);

        Assert.That(visit.Camera.Asks, Is.EqualTo(1));
    }

    /// <summary>
    /// Somebody who comes while the AI still answers is told of at once, and the AI's words about the photo before come
    /// after that as what they are: older.
    /// </summary>
    [Test]
    public async Task WhoComesWhileTheAiAnswers_IsToldOfAtOnce_AndItsWordsAreOlder()
    {
        await using var visit = Follow(Pace);
        var said = new TaskCompletionSource();
        visit.Show(FollowRig.AMan());
        visit.Rig.Model = async (_, stop) =>
        {
            await said.Task.WaitAsync(stop);
            visit.Rig.Turn.TryConclude(Finding.SomethingNew, "Man 1 holds a crowbar.", stop);
        };
        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Rig.Calls.Count == 1, "The AI's turn");
        visit.Show(FollowRig.TwoPeople(man: 1));
        await PassAsync(visit, photos: 1);
        await visit.Rig.UntilToldAsync(2);
        var beforeItsWords = visit.Steps;
        said.SetResult();
        await visit.Rig.UntilToldAsync(3);

        Assert.Multiple(() =>
        {
            Assert.That(beforeItsWords, Is.EqualTo((string[])
            [
                "Man 1 is there: on the left, sitting, types.", "Woman 2 is there: on the right, sitting, reads."
            ]));
            Assert.That((visit.Rig.Told[2].Said, visit.Rig.Told[2].IsOlder),
                Is.EqualTo(("Man 1 holds a crowbar.", true)));
        });
    }

    /// <summary>
    /// A reading that runs as the AI ends is told of after that, and the AI is woken once more for what it showed.
    /// </summary>
    [Test]
    public async Task AReadingThatOutlastsTheAi_IsStillTold()
    {
        await using var visit = Follow(Pace);
        var (said, read) = (new TaskCompletionSource(), new TaskCompletionSource());
        visit.Show(FollowRig.AMan());
        visit.Rig.Model = (_, stop) => said.Task.WaitAsync(stop);
        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Rig.Calls.Count == 1, "The AI's turn");
        visit.ShowAfter(read.Task, FollowRig.TwoPeople(man: 1));
        await PassAsync(visit, photos: 1);
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 2, "The reading beside it");
        said.SetResult();
        await visit.UntilEndedAsync("nothing new", 1);
        var before = visit.Steps.Count;
        visit.End(Finding.NothingNew, "");
        read.SetResult();
        await visit.Rig.UntilToldAsync(2);
        // The next look needs a photo, and shows nothing that is new.
        visit.Show(FollowRig.TwoPeople(man: 1, woman: 2));
        await PassAsync(visit, photos: 2);
        await visit.Rig.UntilAsync(() => visit.Rig.Calls.Count == 2, "The AI's next turn");

        Assert.That((before, visit.Steps[1]), Is.EqualTo((1, "Woman 2 is there: on the right, sitting, reads.")));
    }

    /// <summary>A photo from before something moved can't show it, so the look for that has a new one.</summary>
    [Test]
    public async Task WhatMovesAfterTheNewestPhoto_GetsAPhotoOfItsOwn()
    {
        await using var visit = Follow(Pace);
        var read = new TaskCompletionSource();
        visit.ShowAfter(read.Task, FollowRig.Nobody);
        visit.Rig.Move();
        await PassAsync(visit, photos: 1);
        visit.Rig.MoveAfterSeconds(1);
        visit.ShowInTurn();
        read.SetResult();
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 2, "The reading for the new movement");

        Assert.That(visit.Camera.Asks, Is.EqualTo(3));
    }

    /// <summary>Once another Eye answers, it is asked for nothing.</summary>
    [Test]
    public async Task AnotherEye_IsAskedForNoPhoto()
    {
        await using var visit = Follow(Pace);
        visit.ShowInTurn();
        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 1 && visit.Rig.Clock.Runs(Pace), "The wait");
        visit.Rig.Health = EventPhotosRig.HealthWith([]);
        visit.Rig.Clock.Advance(Pace);
        await Task.Delay(50);

        Assert.That(visit.Camera.Asks, Is.EqualTo(1));
    }

    /// <summary>The Eye's no ends the pace, and the next look has that no in place of an ask of its own.</summary>
    [Test]
    public async Task TheEyesNo_IsObeyed_AndNotTriedRound()
    {
        await using var visit = Follow(Pace);
        var read = new TaskCompletionSource();
        visit.ShowAfter(read.Task, FollowRig.Nobody);
        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 1, "The reading");
        visit.Camera.Refusals.Enqueue(StagedCamera.RefusalWith(ToolRefusal.TooSoon, 60));
        visit.Rig.Clock.Advance(Pace);
        await visit.Rig.UntilAsync(() => visit.Camera.Asks == 2, "The ask it refuses");
        read.SetResult();
        await visit.Rig.UntilAsync(() => visit.Rig.Told.Any(news => news.Why is NoLook.Refused), "Why it can't look");
        await visit.Rig.UntilLookIsSetAsync(10);

        Assert.That(visit.Camera.Asks, Is.EqualTo(2));
    }

    /// <summary>A still that takes long has no second ask waiting behind it.</summary>
    [Test]
    public async Task ASlowPhoto_NeverLetsThemPileUp()
    {
        await using var visit = Follow(Pace);
        visit.ShowInTurn();
        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 1, "The reading");
        visit.Camera.StillTakes = TimeSpan.FromSeconds(8);
        visit.Rig.Clock.Advance(Pace);
        await visit.Rig.UntilAsync(() => visit.Camera.Asks == 2, "The slow one");
        visit.Rig.Clock.Advance(TimeSpan.FromSeconds(7));
        await Task.Delay(50);

        Assert.That((visit.Camera.Asks, visit.Camera.BusyAnswers), Is.EqualTo((2, 0)));
    }

    /// <summary>Each look beside the AI has its own cost, and none begins when it could pass the day's most.</summary>
    [TestCase(1.0, 1, TestName = "With no room beside the turn, nothing is read beside it")]
    [TestCase(0.1, 2, TestName = "With room, the look beside it is counted by itself")]
    public async Task TheDaysBrake_CountsBoth(double dollars, int costs)
    {
        await using var visit = Follow(Pace);
        visit.Show(FollowRig.AMan());
        visit.Rig.TurnCost = (decimal)dollars;
        visit.Rig.Model = (_, stop) => Task.Delay(Timeout.Infinite, stop);
        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Rig.Calls.Count == 1, "The AI's turn");
        visit.Show(FollowRig.AMan(like: 1));
        await PassAsync(visit, photos: 1);
        await Task.Delay(50);

        Assert.That((visit.Rig.Costs.Count, visit.Reader.Asks.Count), Is.EqualTo((costs, costs)));
    }

    /// <summary>Quiet and the end of the chat stop the photos as well as the turn.</summary>
    [Test]
    public async Task QuietAndTheEndOfTheChat_EndBoth([Values] bool quiet)
    {
        await using var visit = Follow(Pace);
        visit.ShowInTurn();
        visit.Rig.Move();
        await PassAsync(visit, photos: 1);
        await visit.Rig.UntilAsync(() => visit.Rig.Clock.Runs(Pace), "The wait for the next");
        if (quiet) visit.Rig.Watch.SetQuiet(true);
        else await visit.Rig.Watch.DisposeAsync();
        visit.Rig.Clock.Advance(Pace);
        await Task.Delay(50);

        Assert.That(visit.Camera.Asks, Is.EqualTo(2));
    }

    /// <summary>
    /// The log has each person's number, place, posture and what is new as fixed choices, and no word of the model's.
    /// </summary>
    [Test]
    public async Task TheLog_HasEachPersonOfALook_AndNoFreeText()
    {
        await using var visit = new FollowRig();
        visit.Show(FollowRig.AMan("opens a window", "standing"));
        await visit.LookAsync();
        visit.Show(FollowRig.AMan("opens a window", "walking", like: 1, spot: "right"));
        await visit.LookAsync();
        visit.Show(FollowRig.AMan("opens a window", "walking", like: 1, spot: "right"));
        await visit.LookAsync();
        var lines = visit.Rig.Log.Lines.Select(line => line.Text).ToList();
        var persons = lines.Select(line => line.Split(", person ")).Where(parts => parts.Length == 2)
            .Select(parts => $"person {parts[1]}");

        Assert.Multiple(() =>
        {
            Assert.That(persons, Is.EqualTo((string[])
            [
                "person 1: left, standing. New: Came.", "person 1: right, walking. New: Posture, Moved, Does.",
                "person 1: right, walking. New: nothing."
            ]));
            foreach (var free in (string[])["window", "hoodie", "black", "boots"])
                Assert.That(lines, Has.None.Contains(free));
        });
    }

    /// <summary>A visit whose sensors go on noticing, with this pace.</summary>
    private static FollowRig Follow(TimeSpan pace)
    {
        var visit = new FollowRig(most: WakeLimits.Default with { PhotoEvery = pace, DayDollars = 1 });
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        return visit;
    }

    /// <summary>Lets the pace's next wait pass, and waits until that many more photos came after the first.</summary>
    private static async Task PassAsync(FollowRig visit, int photos)
    {
        await visit.Rig.UntilAsync(() => visit.Story.Photos.ListLast(100).Count >= photos &&
                                         visit.Rig.Clock.Runs(Pace), $"The wait for photo {photos + 1}");
        visit.Rig.Clock.Advance(Pace);
        await visit.Rig.UntilAsync(() => visit.Story.Photos.ListLast(100).Count > photos, $"Photo {photos + 1}");
    }
}
