using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed.Sooner;

/// <summary>
/// That somebody went is told once the person finder has two newer photos of nobody. It waits for no model, and not for
/// whoever comes next.
/// </summary>
public sealed class GoneSoonerTests
{
    private const string Gone = "They are gone. I didn't see which way they went.";

    /// <summary>
    /// The AI hangs and no other look is ever answered. The line comes all the same, once, in the block of the one who
    /// went.
    /// </summary>
    [Test]
    public async Task TwoPhotosOfNobody_TellThatTheyWent()
    {
        await using var stage = await WatchAManAsync(Never);
        var before = stage.Rig.Follow.Reader.Asks.Count;

        stage.ShowNobody();
        await stage.TakeUntilToldAsync(2, photos: 12);
        await stage.UntilToldAsync(2);
        await stage.Rig.TakeAsync(6);
        await Task.Delay(TimeSpan.FromMilliseconds(200));

        var told = stage.Rig.Follow.Rig.Told;
        Assert.Multiple(() =>
        {
            Assert.That(stage.Rig.Follow.Steps.Skip(1), Is.EqualTo((string[])[Gone]));
            Assert.That(told[1].MovementAt, Is.EqualTo(told[0].MovementAt), "in their own block");
            Assert.That(stage.Rig.Follow.Reader.Asks.Skip(before).Count(ask => ask.IsACount), Is.LessThan(2),
                "no look was needed for it");
        });
    }

    /// <summary>
    /// The finder gets every photo that comes, half a second apart, and two in a row may both miss them. So they went
    /// only once there is nobody for about a second.
    /// </summary>
    [Test]
    public async Task EveryPhotoIsLookedAt_AndHalfASecondOfNobody_IsNotEnough()
    {
        await using var stage = await WatchAManAsync(Never);
        await stage.TakeUntilAsync(() => false, photos: 4);
        var before = stage.Finder.Asked.Count;

        stage.ShowNobody();
        await stage.TakeUntilAsync(() => false, photos: 2);
        var asked = stage.Finder.Asked.Count - before;
        stage.Finder.Boxes = [JudgeRig.Person];
        await stage.TakeUntilAsync(() => false, photos: 2);

        Assert.That(asked, Is.EqualTo(2));
        Assert.That(stage.Rig.Follow.Steps, Has.Count.EqualTo(1));
    }

    /// <summary>One photo may miss them, so while they are in every other one nobody is told that they went.</summary>
    [Test]
    public async Task OnePhotoOfNobody_IsNotEnough()
    {
        await using var stage = await WatchAManAsync(Never);

        for (var photo = 0; photo < 6; photo++)
        {
            stage.Finder.Boxes = photo % 2 == 0 ? [] : [JudgeRig.Person];
            await stage.Rig.TakeAsync(2);
            await Task.Delay(TimeSpan.FromMilliseconds(30));
        }

        Assert.That(stage.Rig.Follow.Steps, Has.Count.EqualTo(1));
    }

    /// <summary>Something too faint for a box may be them, and so may whoever only the model saw.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task WhereTheFinderIsNotSure_ItDoesNotSaySo(bool isFaint)
    {
        await using var stage = await WatchAManAsync(Never, isFound: isFaint);

        stage.Finder.Boxes = [];
        stage.Finder.CallsForALook = isFaint;
        await stage.Rig.TakeAsync(8);
        await Task.Delay(TimeSpan.FromMilliseconds(200));

        Assert.That(stage.Rig.Follow.Steps.Where(line => line!.Contains("gone")), Is.Empty);
    }

    /// <summary>
    /// A photo from before they went, read after that, doesn't bring them back. With a knife in it, it is a warning all
    /// the same.
    /// </summary>
    [TestCase("", 2)]
    [TestCase("knife", 3)]
    public async Task AnOlderPhoto_OnlyWarns(string holds, int least)
    {
        var read = new TaskCompletionSource<string>();
        await using var stage = await WatchAManAsync(() => read.Task);
        // Two boxes have a look beside the AI's turn begin, and the answer to that one is late.
        stage.Finder.Boxes = [JudgeRig.Person, JudgeRig.Person with { Area = new ViewArea(0.7, 0.3, 0.1, 0.5) }];
        await stage.TakeUntilAsync(() => stage.Rig.Follow.Reader.Asks.Count >= 4, photos: 8);
        var looks = stage.Rig.Follow.Reader.Asks.Count;

        stage.ShowNobody();
        await stage.TakeUntilToldAsync(2, photos: 12);
        await stage.UntilToldAsync(2);
        read.SetResult(FollowRig.AMan(holds: holds));
        await stage.TakeUntilAsync(() => stage.Rig.Follow.Steps.Count >= least, photos: 6);
        await Task.Delay(TimeSpan.FromMilliseconds(200));

        var after = string.Join(' ', stage.Rig.Follow.Steps.Skip(2));
        Assert.That(looks, Is.GreaterThan(2), "the older photo was being read");
        Assert.That(stage.Rig.Follow.Steps[1], Is.EqualTo(Gone));
        Assert.That(after, holds.Length > 0 ? Does.Contain(holds) : Is.Empty);
    }

    /// <summary>The first look told of a man, and the AI hangs from then on.</summary>
    /// <param name="next">What the looks after it are answered with.</param>
    /// <param name="isFound">Whether the person finder has him too.</param>
    private static async Task<SoonerStage> WatchAManAsync(Func<Task<string>> next, bool isFound = true)
    {
        var stage = new SoonerStage();
        stage.Rig.Follow.Rig.Model = (_, stop) => Task.Delay(Timeout.Infinite, stop);
        stage.ShowDescriptions(() => Task.FromResult(FollowRig.AMan()), next);
        stage.ShowSomebody();
        if (!isFound) stage.Finder.Boxes = [];
        await stage.MoveAsync();
        await stage.Rig.Follow.Rig.UntilAsync(() => stage.Rig.Follow.Rig.Calls.Count == 1, "The AI is woken");
        return stage;
    }

    private static async Task<string> Never()
    {
        await Task.Delay(Timeout.InfiniteTimeSpan);
        return "";
    }
}
