using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Beside;

/// <summary>
/// The Eye never stops watching while it thinks: with single photos and a Manager agent that hangs, whoever comes and
/// whatever they hold is found, read and told of all the same.
/// </summary>
public sealed class WatchGoesOnTests
{
    /// <summary>The pace the program's main setup has.</summary>
    private static readonly TimeSpan Pace = TimeSpan.FromSeconds(5);

    /// <summary>Another picture than the one the camera gives at first.</summary>
    private const string AnotherPicture = "src/Nagwag.Devices.Emulators/Camera/Pictures/night-002.jpg";

    /// <summary>How long it rests after a fault.</summary>
    private static readonly TimeSpan Rest = WakeLimits.AfterAFailure;

    /// <summary>Somebody new in the next photo is told of while the Manager still hangs.</summary>
    [Test]
    public async Task SomebodyNew_IsToldOf_WhileTheManagerHangs()
    {
        await using var rig = await HangAsync();
        ShowTwo(rig);
        await rig.Follow.PassThePaceAsync(Pace, photos: 1);
        await rig.Follow.Rig.UntilToldAsync(2);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Follow.Steps[1], Does.StartWith("Somebody else, in a black dress, is sitting and reading"));
            Assert.That(rig.Finder.Asked, Has.Count.EqualTo(2), "the person finder looked at the second photo too");
            Assert.That(rig.Follow.Rig.Calls, Has.Count.EqualTo(1), "the Manager is still in its one turn");
        });
    }

    /// <summary>A weapon in the next photo is warned of while the Manager still hangs.</summary>
    [Test]
    public async Task AWeapon_IsWarnedOf_WhileTheManagerHangs()
    {
        await using var rig = await HangAsync();
        rig.Follow.Show(FollowRig.AMan(like: 1, holds: "a knife"));
        await rig.Follow.PassThePaceAsync(Pace, photos: 1);
        await rig.Follow.Rig.UntilToldAsync(2);

        Assert.That(rig.Follow.Steps.Skip(1), Has.Some.Contains("knife"));
        Assert.That(rig.Follow.Rig.Calls, Has.Count.EqualTo(1), "the Manager is still in its one turn");
    }

    /// <summary>One photo that doesn't come costs ten seconds, never the rest of the Manager's turn.</summary>
    [Test]
    public async Task AMissedPhoto_EndsNothing()
    {
        await using var rig = await HangAsync();
        var (follow, clock) = (rig.Follow, rig.Follow.Rig.Clock);
        follow.Camera.Refusals.Enqueue(StagedCamera.RefusalWith(ToolRefusal.TooSoon, 60));
        follow.Show(FollowRig.AMan(like: 1, holds: "a knife"));
        await follow.Rig.UntilAsync(() => clock.Runs(Pace), "The wait for the next photo");
        clock.Advance(Pace);
        await follow.Rig.UntilAsync(() => follow.Camera.Asks == 2, "The ask the Eye refuses");
        await PassSecondsAsync(rig, Rest.TotalSeconds - 2);
        var whileItRests = follow.Camera.Asks;
        await PassSecondsAsync(rig, 4);
        await follow.Rig.UntilToldAsync(2);

        Assert.That(whileItRests, Is.EqualTo(2), "the Eye's no isn't tried round");
        Assert.That(follow.Steps.Skip(1), Has.Some.Contains("knife"));
    }

    /// <summary>One photo that can't be read costs ten seconds too.</summary>
    [Test]
    public async Task AFailedReading_EndsNothing()
    {
        await using var rig = await HangAsync();
        rig.Follow.Fail(new InvalidOperationException());
        await rig.Follow.PassThePaceAsync(Pace, photos: 1);
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Reader.Asks.Count == 4, "The reading that fails");
        rig.Follow.Show(FollowRig.AMan(like: 1, holds: "a knife"));
        await PassSecondsAsync(rig, Rest.TotalSeconds + 2);
        await rig.Follow.Rig.UntilToldAsync(2);

        Assert.That(rig.Follow.Steps.Skip(1), Has.Some.Contains("knife"));
    }

    /// <summary>With nobody noticed no photo is taken, and once somebody is again they are looked at.</summary>
    [Test]
    public async Task WhileNobodyIsNoticed_NoPhotoIsTaken_AndAfterThatTheyComeAgain()
    {
        await using var rig = await HangAsync();
        rig.Follow.Rig.Watch.Hear(SensorsNow.Nothing);
        await PassSecondsAsync(rig, 15);
        var whileNobody = rig.Follow.Camera.Asks;
        ShowTwo(rig);
        rig.Follow.Rig.Watch.Hear(SensorsNow.Notices);
        await PassSecondsAsync(rig, 3);
        await rig.Follow.Rig.UntilToldAsync(2);

        Assert.That(whileNobody, Is.EqualTo(1));
        Assert.That(rig.Follow.Steps[1], Does.StartWith("Somebody else"));
    }

    /// <summary>In quiet no photo is taken, also when it came in the middle of the Manager's turn.</summary>
    [Test]
    public async Task InQuiet_NoPhotoIsTaken()
    {
        await using var rig = await HangAsync();
        rig.Follow.Rig.Watch.SetQuiet(true);
        await PassSecondsAsync(rig, 45);

        Assert.That((rig.Follow.Camera.Asks, rig.Follow.Rig.Told.Count), Is.EqualTo((1, 1)));
    }

    /// <summary>While a Manager hangs, the Eye is asked for twelve photos a minute at most.</summary>
    [Test]
    public async Task TheEye_IsAskedNoOftenerThanThePace()
    {
        await using var rig = await HangAsync();
        await PassSecondsAsync(rig, 50);

        Assert.That(rig.Follow.Camera.Asks, Is.InRange(9, 11));
        var stills = rig.Follow.Camera.Stills;
        Assert.That(stills.Zip(stills.Skip(1), (one, next) => next - one), Is.All.GreaterThanOrEqualTo(Pace));
    }

    /// <summary>A camera its heat has slowed rests its ten seconds between two photos all the same.</summary>
    [Test]
    public async Task ASlowedCamera_KeepsItsRest()
    {
        await using var rig = await HangAsync();
        rig.Follow.Camera.IsSlowed = true;
        await PassSecondsAsync(rig, 45);

        var stills = rig.Follow.Camera.Stills;
        Assert.That(stills, Has.Count.GreaterThanOrEqualTo(3));
        Assert.That(stills.Zip(stills.Skip(1), (one, next) => next - one),
            Is.All.GreaterThanOrEqualTo(TimeSpan.FromSeconds(10)));
    }

    /// <summary>
    /// While one photo is read the next ones wait. Then the newest is read, and those before it count as not looked at.
    /// </summary>
    [Test]
    public async Task WhenReadingIsSlow_TheNewestGoesFirst_AndTheRestCountAsNotLookedAt()
    {
        await using var rig = await HangAsync();
        var (follow, read) = (rig.Follow, new TaskCompletionSource());
        follow.ShowAfter(read.Task, FollowRig.AMan(like: 1));
        await follow.PassThePaceAsync(Pace, photos: 1);
        // Without this wait the third photo may be there before the second is read, and would be read in its place.
        await follow.Rig.UntilAsync(() => follow.Reader.Asks.Count == 4, "The reading of the second photo");
        for (var photos = 2; photos <= 3; photos++) await follow.PassThePaceAsync(Pace, photos);
        // Only the newest photo is this picture, so the request itself says which one is read.
        var newest = await File.ReadAllBytesAsync(RepositoryFolder.PathOf(AnotherPicture));
        follow.Camera.Still = newest;
        await follow.PassThePaceAsync(Pace, photos: 4);
        var (asked, before) = (follow.Reader.Asks.Count, follow.Rig.Passed.Count.NotLooked);
        read.SetResult();
        await follow.Rig.UntilAsync(() => follow.Reader.Asks.Count == 6, "The reading of the newest photo");

        Assert.Multiple(() =>
        {
            // Each photo is one short question and one description, side by side.
            Assert.That(asked, Is.EqualTo(4), "one photo is read at a time");
            Assert.That(before, Is.Zero, "any of them may still be read");
            Assert.That(follow.Rig.Passed.Count.NotLooked, Is.EqualTo(2));
            Assert.That(follow.Reader.Asks.Select(ask => Holds(ask, newest)),
                Is.EqualTo(new[] { false, false, false, false, true, true }), "the newest is read right after");
        });
    }

    /// <summary>
    /// A question of the Manager's waits while a new photo is read, and the next new photo while the question is.
    /// </summary>
    [Test]
    public async Task AQuestionOfTheManagers_NeverReadsBesideANewPhoto()
    {
        await using var rig = await HangAsync();
        var (follow, read) = (rig.Follow, new TaskCompletionSource());
        follow.ShowAfter(read.Task, FollowRig.AMan(like: 1));
        await follow.PassThePaceAsync(Pace, photos: 1);
        await follow.Rig.UntilAsync(() => follow.Reader.Asks.Count == 4, "The reading of the new photo");

        var reader = new PictureReader(follow.Reader, ReadingLimits.Default, TimeProvider.System);
        var tools = new LookTools(follow.Rig.Turn, new EyePhotographer(follow.Camera.OpenAsync, PhotoLimits.Default,
            follow.Rig.Clock), reader, EventPhotoLimits.Default, follow.Rig.People);
        var asking = tools.LookNow("What does he hold?", CancellationToken.None);
        await Task.Delay(50);
        var meanwhile = follow.Reader.Asks.Count;
        read.SetResult();
        await asking.WaitAsync(TimeSpan.FromSeconds(20));

        Assert.That((meanwhile, follow.Reader.Asks.Count), Is.EqualTo((4, 5)));
    }

    /// <summary>A sensor that is stuck on has the looks pause, and then no photo is taken in between either.</summary>
    [Test]
    public async Task ASensorStuckOn_HasNoPhotosTakenBetweenPausedLooks()
    {
        await using var visit = new FollowRig(most: WakeLimits.Default with { PhotoEvery = Pace });
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        visit.Rig.Move();
        for (var second = 0; second < 90; second++) await PassASecondAsync(visit);
        var before = visit.Camera.Asks;
        for (var second = 0; second < 60; second++) await PassASecondAsync(visit);

        Assert.That(visit.Camera.Asks - before, Is.LessThanOrEqualTo(7));
        Assert.That(visit.Rig.Passed.Count.NotLooked, Is.LessThanOrEqualTo(1));
    }

    /// <summary>
    /// A man at his desk was told of, the sensors go on noticing, and the Manager that was woken for him never answers.
    /// </summary>
    private static async Task<JudgeRig> HangAsync()
    {
        var rig = new JudgeRig(WakeLimits.Default with { PhotoEvery = Pace, HandsEvery = TimeSpan.Zero },
            JudgeRig.Person);
        rig.Follow.Rig.Watch.Hear(SensorsNow.Notices);
        rig.Follow.Show(FollowRig.AMan());
        rig.Follow.Rig.Model = (_, stop) => Task.Delay(Timeout.Infinite, stop);
        rig.Follow.Rig.Move();
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Rig is { Calls.Count: 1, Told.Count: 1 }, "The turn");
        return rig;
    }

    /// <summary>Whether this photo went out whole with the request.</summary>
    private static bool Holds(KeptAsk ask, byte[] photo) => ask.Messages.SelectMany(message => message.Contents)
        .OfType<DataContent>().Any(sent => sent.Data.Span.SequenceEqual(photo));

    /// <summary>A woman sits down at the right, whom the finder and the reader both see beside the man.</summary>
    private static void ShowTwo(JudgeRig rig)
    {
        rig.Finder.Boxes = [JudgeRig.Person, JudgeRig.Person with { Area = new ViewArea(0.7, 0.3, 0.2, 0.6) }];
        rig.Follow.Show(FollowRig.TwoPeople(man: 1));
    }

    private static async Task PassSecondsAsync(JudgeRig rig, double seconds)
    {
        for (var second = 0; second < seconds; second++) await PassASecondAsync(rig.Follow);
    }

    /// <summary>One second passes, and what it sets off has real time to run.</summary>
    private static async Task PassASecondAsync(FollowRig visit)
    {
        visit.Rig.Clock.Advance(TimeSpan.FromSeconds(1));
        await Task.Delay(TimeSpan.FromMilliseconds(30));
    }
}
