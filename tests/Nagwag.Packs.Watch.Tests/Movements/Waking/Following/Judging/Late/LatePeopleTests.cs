using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Late;

/// <summary>Whoever only the row finds is never dropped, and nobody who was told of is told of again.</summary>
public sealed class LatePeopleTests
{
    /// <summary>What came between the set with nobody and the find.</summary>
    public enum Since
    {
        Nothing,
        ALookWithNobody,
        AnotherVisit
    }

    /// <summary>
    /// A set of three was judged to have nobody. The row then finds somebody in its second photo and in its first. They
    /// wait to be told once, with that photo, and the set is raised once.
    /// </summary>
    [Test]
    public async Task SomebodyInAnOlderPhotoOfASet_RaisesIt_Once([Values] Since since)
    {
        await using var rig = await LateRig.OpenAsync();
        var (first, second, third) = (rig.Photo(1), rig.Photo(2), rig.Photo(3));
        Assert.That(await rig.AnswerAsync(await rig.AskAsync(first, second, third)), Is.EqualTo(PersonVerdict.Nobody));
        if (since is Since.ALookWithNobody) await rig.LookAsync(rig.Photo(9), 0);
        if (since is Since.AnotherVisit) rig.Judge.BeginVisit();
        var before = rig.Rig.Logged.Count;

        await rig.LookInTheRowAsync(second, 1);
        await rig.LookInTheRowAsync(first, 1);

        var late = rig.TakeAll().Single();
        Assert.That((late.Photo, late.People.Count, late.Verdict?.Finder, late.Verdict?.Verdict),
            Is.EqualTo((second, 1, SpotterSaid.Person, PersonVerdict.Maybe)));
        Assert.That(rig.Rig.Logged.Skip(before).Single(), Does.Contain("14:00:02"));
    }

    /// <summary>
    /// Somebody in the newest photo of a set is told of by the visit itself as long as nothing is newer, and else waits
    /// here too.
    /// </summary>
    [TestCase(false, 0)]
    [TestCase(true, 1)]
    public async Task SomebodyInTheNewestPhoto_IsToldOfOneWay(bool isOver, int late)
    {
        await using var rig = await LateRig.OpenAsync();
        var photo = rig.Photo(3);
        var (finds, visit) = (await rig.AskAsync(photo), rig.Judge.Visit);
        rig.Show(1);
        if (isOver) rig.Judge.BeginVisit();
        await rig.AnswerAsync(finds);
        // Whoever waited for the look raises the set a moment after it, beside this test.
        if (!isOver) await rig.Rig.Follow.Rig.UntilAsync(() => rig.Rig.Logged.Count == 2, "The raised verdict");

        await rig.LookInTheRowAsync(photo, 1);

        Assert.That(rig.TakeAll(), Has.Count.EqualTo(late));
        Assert.That(visit.Maybes.HasOpen, Is.EqualTo(late == 0));
    }

    /// <summary>
    /// Whoever waited for the look at the newest photo raised the set, so an older photo of it with them raises it no
    /// second time, and they aren't told of twice.
    /// </summary>
    [Test]
    public async Task ASetRaisedByItsNewestPhoto_IsNotRaisedAgain()
    {
        await using var rig = await LateRig.OpenAsync();
        var (older, newest) = (rig.Photo(1), rig.Photo(2));
        var finds = await rig.AskAsync(older, newest);
        rig.Show(1);
        await rig.AnswerAsync(finds);
        await rig.Rig.Follow.Rig.UntilAsync(() => rig.Rig.Logged.Count == 2, "The raised verdict");

        await rig.LookInTheRowAsync(older, 1);

        Assert.That((rig.Rig.Logged.Count, rig.TakeAll().Count), Is.EqualTo((2, 0)));
    }

    /// <summary>
    /// The finder has them by the time the model answers, but a newer look saw nobody meanwhile. The set is judged with
    /// them, and they aren't dropped for being older.
    /// </summary>
    [Test]
    public async Task SomebodyFoundBeforeTheAnswer_CountsThoughALookIsNewer()
    {
        await using var rig = await LateRig.OpenAsync();
        var (older, newest) = (rig.Photo(1), rig.Photo(2));
        var finds = await rig.AskAsync(older, newest);
        await rig.FinishAsync(newest);
        await rig.LookInTheRowAsync(older, 1);
        await rig.LookAsync(rig.Photo(9), 0);

        var verdict = await rig.AnswerAsync(finds);

        Assert.That(verdict, Is.EqualTo(PersonVerdict.Maybe));
        Assert.That(rig.TakeAll().Single().Photo, Is.EqualTo(older));
    }

    /// <summary>The visit knows of one already, so one more photo of one is no news, and one of two is.</summary>
    [TestCase(1, 0)]
    [TestCase(2, 1)]
    public async Task SomebodyTheyWereToldOf_IsNotToldAgain(int found, int late)
    {
        await using var rig = await LateRig.OpenAsync();
        var (first, second) = (rig.Photo(1), rig.Photo(2));
        await rig.AnswerAsync(await rig.AskAsync(first, second));
        await rig.LookAsync(rig.Photo(5), 1);
        rig.Judge.BeginVisit();

        await rig.LookInTheRowAsync(first, found);

        Assert.That(rig.TakeAll(), Has.Count.EqualTo(late));
    }

    /// <summary>A photo that was in no set is heard too, once its visit is over.</summary>
    [Test]
    public async Task SomebodyInAPhotoOfNoSet_IsNotDropped()
    {
        await using var rig = await LateRig.OpenAsync();
        var photo = rig.Photo(1);
        await rig.LookAsync(rig.Photo(5), 0);

        await rig.LookInTheRowAsync(photo, 1);

        var late = rig.TakeAll().Single();
        Assert.That((late.Photo, late.Verdict), Is.EqualTo((photo, (object?)null)));
    }
}
