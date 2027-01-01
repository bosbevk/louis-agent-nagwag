using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

/// <summary>
/// The finder looks at each photo of a visit before the reader does. The verdict goes to the log and a test's record,
/// and it decides whether the person is told of somebody.
/// </summary>
public sealed class JudgedLookTests
{
    /// <summary>The photo goes out with a close-up, and both see the man.</summary>
    [Test]
    public async Task BothSeeAPerson_AndTheReaderGetsTheCloseUp()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Follow.Show(FollowRig.AMan());

        await rig.Follow.LookAsync();

        Assert.That(rig.CountPictures(0), Is.EqualTo(2), "the photo and one close-up");
        Assert.That(rig.Verdicts.Single() is
        {
            Finder: SpotterSaid.Person, Model: ModelSaid.Person, Verdict: PersonVerdict.Person, CloseUps: 1, Maybes: 0
        }, Is.True, $"{rig.Verdicts.Single()}");
        Assert.That(rig.Logged.Single(), Does.Contain(": person. The person finder says person, the model person."));
    }

    /// <summary>Somebody only the finder sees is told as a maybe, with the photo it is about.</summary>
    [Test]
    public async Task AMaybe_IsToldAsOne_WithItsPhoto()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);

        await rig.LookUntilToldAsync(1);

        Assert.That(rig.Verdicts.Single().Verdict, Is.EqualTo(PersonVerdict.Maybe));
        Assert.That(rig.Follow.Steps, Is.EqualTo(new[] { "Maybe a person, on the left. I'm still looking." }));
        Assert.That(rig.Follow.Rig.Told.Single().HasPhoto, Is.True);
    }

    /// <summary>
    /// That a maybe left the count open is no line of its own, also when the Manager's turn fails.
    /// </summary>
    [Test]
    public async Task AMaybe_IsToldOnce_WhenTheManagerFails()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Follow.Rig.Model = (_, _) => Task.FromException(new InvalidOperationException());

        rig.Follow.Rig.Move();
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.CountEnds("was lost to a fault") > 0 &&
                                              rig.Follow.Steps.Any(line => line is not null), "The maybe");

        Assert.That(rig.Follow.Steps.Where(line => line is not null),
            Is.EqualTo(new[] { "Maybe a person, on the left. I'm still looking." }));
    }

    /// <summary>A reader that fails says nothing of nobody, and what the finder saw still stands.</summary>
    [TestCase(true, PersonVerdict.Maybe)]
    [TestCase(false, null)]
    public async Task AFailedRead_IsNeverNobody(bool finds, PersonVerdict? expected)
    {
        await using var rig = new JudgeRig(null, finds ? [JudgeRig.Person] : []);
        rig.Follow.Show("not the form");

        rig.Follow.Rig.MoveAfterSeconds(3);
        await rig.Follow.Rig.UntilAsync(() => rig.Verdicts.Count > 0, "The verdict");

        Assert.That((rig.Verdicts[0].Model, rig.Verdicts[0].Verdict), Is.EqualTo((ModelSaid.CannotTell, expected)));
    }

    /// <summary>A look waits a moment for a slow finder and goes on. What it finds meanwhile still counts.</summary>
    [Test]
    public async Task ALateFind_HoldsUpNoLook_AndCountsForTheVerdict()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        var takes = rig.Finder.TakesToLook = TimeSpan.FromSeconds(1.4);
        var waits = SpotLimits.Default.LookWaits;
        var (clock, answer) = (rig.Follow.Rig.Clock, new TaskCompletionSource());
        rig.Follow.ShowAfter(answer.Task, FollowRig.Nobody);

        rig.Follow.Rig.MoveAfterSeconds(3);
        await rig.Follow.Rig.UntilAsync(() => clock.Runs(waits) && clock.Runs(takes), "The wait for the finder");
        clock.Advance(waits);
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Reader.Asks.Count == 2, "The look without the finder");
        // The find comes while the model still reads, so nothing of the turn's own end plays a part.
        (rig.Finder.TakesToLook, var next) = (TimeSpan.Zero, new EyePhoto(new byte[1], ""));
        clock.Advance(takes - waits);
        await rig.Follow.Rig.UntilAsync(() =>
        {
            // Nothing is looked at beside a look that still runs, so once this one is, the late find is there.
            rig.Book.LookBeside(next, CancellationToken.None);
            return rig.Book.FindDone(next) is not null;
        }, "The late find");
        answer.SetResult();
        await rig.Follow.UntilEndedAsync("nothing new", times: 1);

        Assert.That(rig.CountPictures(0), Is.EqualTo(1), "a close-up of a photo that wasn't looked at yet");
        Assert.That(rig.Verdicts[^1].Verdict, Is.EqualTo(PersonVerdict.Maybe), "an old verdict came last");
        Assert.That(rig.Verdicts, Has.Count.EqualTo(1));
    }

    /// <summary>What was too faint or cut off for a box makes no verdict, and still the log tells of it.</summary>
    [Test]
    public async Task SomethingTooFaint_IsInTheLog()
    {
        await using var rig = new JudgeRig();
        rig.Finder.CallsForALook = true;

        await rig.Follow.LookAsync();

        Assert.That(rig.Verdicts.Single().Finder, Is.EqualTo(SpotterSaid.None));
        Assert.That(rig.Logged.Single(), Does.Contain("Photos with something too faint or cut off for a box: 1."));
    }

    /// <summary>Somebody both saw stays a person when the finder misses them later in the visit.</summary>
    [Test]
    public async Task SomebodyBothSaw_StaysAPerson()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Follow.Show(FollowRig.AMan());
        await rig.Follow.LookAsync();

        rig.Finder.Boxes = [];
        rig.Follow.Show(FollowRig.AMan(like: 1));
        await rig.Follow.LookAsync();

        Assert.That(rig.Verdicts.Select(verdict => verdict.Verdict),
            Is.EqualTo(new PersonVerdict?[] { PersonVerdict.Person, PersonVerdict.Person }));
    }

    /// <summary>Whoever only one of the two saw beside a sure person is a maybe.</summary>
    [Test]
    public async Task MoreThanTheReaderCounts_AreMaybes()
    {
        var second = JudgeRig.Person with { Area = new ViewArea(0.7, 0.3, 0.2, 0.6), Score = 0.4 };
        await using var rig = new JudgeRig(null, JudgeRig.Person, second);
        rig.Follow.Show(FollowRig.AMan());

        await rig.Follow.LookAsync();

        Assert.That((rig.Verdicts[0].Verdict, rig.Verdicts[0].Maybes), Is.EqualTo((PersonVerdict.Person, 1)));
    }

    /// <summary>Quiet asked for while the finder still looks keeps the photo from the reader.</summary>
    [Test]
    public async Task QuietDuringTheFindersLook_KeepsThePhotoFromTheReader()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Finder.TakesToLook = TimeSpan.FromMinutes(5);
        var (clock, waits) = (rig.Follow.Rig.Clock, SpotLimits.Default.LookWaits);
        rig.Follow.Rig.MoveAfterSeconds(3);
        await rig.Follow.Rig.UntilAsync(() => clock.Runs(waits) && rig.Finder.Asked.Count == 1, "The finder's look");

        rig.Follow.Rig.Watch.SetQuiet(true);
        rig.Follow.Rig.Watch.SetQuiet(false);
        clock.Advance(waits);
        await Task.Delay(100);

        Assert.That(rig.Follow.Reader.Asks.Count, Is.Zero);
    }

    /// <summary>In quiet nothing reaches the finder or the reader.</summary>
    [Test]
    public async Task InQuiet_NoPhotoReachesTheFinder()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Follow.Rig.Watch.SetQuiet(true);

        rig.Follow.Rig.MoveAfterSeconds(3);
        rig.Follow.Rig.Clock.Advance(TimeSpan.FromSeconds(30));
        await Task.Delay(100);

        Assert.That((rig.Finder.Asked.Count, rig.Follow.Reader.Asks.Count), Is.EqualTo((0, 0)));
    }
}
