using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Tests.Photos.Asking;

/// <summary>
/// The camera's turn is kept until the Eye has answered, whoever left meanwhile, and always comes free again.
/// </summary>
public sealed class CameraTurnTests
{
    /// <summary>The longest a still takes, from its start.</summary>
    private static readonly TimeSpan LongStill = TimeSpan.FromSeconds(9);

    /// <summary>How long a test waits in real time for a photo that should come.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    /// <summary>The shortest times a person may set.</summary>
    private static readonly PhotoLimits Shortest = PhotoLimits.Default with
    {
        Time = PhotoLimits.TimeRange.Least,
        TurnWait = PhotoLimits.TurnWaitRange.Least
    };

    /// <summary>
    /// A movement's photo reaches the camera with a tenth of a second to spare and has the longest still, and a person
    /// asks right after it. Both photos come, and the camera is never asked while it is at work.
    /// </summary>
    [Test]
    public async Task AMovementsLateAsk_AndAPersonsRightAfter_BothCome()
    {
        var justInTime = EventPhotoLimits.Default.UntilAsked - TimeSpan.FromSeconds(0.1);
        var camera = new StagedCamera { StillTakes = LongStill, OpeningTakes = justInTime };
        var photographer = new EyePhotographer(camera.OpenAsync, Shortest, camera.Clock);

        var movements = TakeByItselfAsync(photographer);
        await camera.UntilAsync(() => camera.Clock.Runs(justInTime), "The opening");
        var persons = photographer.TakeAsync(CancellationToken.None);
        await camera.UntilAsync(() => camera.Clock.Runs(Shortest.TurnWait), "The person's wait");
        await camera.PassAsync(justInTime);
        await camera.PassAsync(LongStill);
        await camera.UntilAsync(() => camera.Stills.Count == 2 || persons.IsCompleted, "The person's still");
        camera.Clock.Advance(LongStill);

        Assert.That((await movements)?.Jpeg.ToArray(), Is.EqualTo(StagedCamera.Picture));
        Assert.That((await persons).Jpeg.ToArray(), Is.EqualTo(StagedCamera.Picture));
        Assert.That(camera.BusyAnswers, Is.Zero);
    }

    /// <summary>
    /// A person who stops theirs has their own stop back at once. When they ask again, the camera is asked only once it
    /// has ended the still they left.
    /// </summary>
    [Test]
    public async Task APersonWhoStops_AndAsksAgain_MeetsAFreeCamera()
    {
        var camera = new StagedCamera { StillTakes = LongStill };
        var photographer = new EyePhotographer(camera.OpenAsync, Shortest, camera.Clock);
        using var stop = new CancellationTokenSource();

        var first = photographer.TakeAsync(stop.Token);
        await camera.UntilAsync(() => camera.Clock.Runs(LongStill), "The first still");
        camera.Clock.Advance(TimeSpan.FromSeconds(1));
        await stop.CancelAsync();
        Assert.CatchAsync<OperationCanceledException>(() => first);

        var second = photographer.TakeAsync(CancellationToken.None);
        await camera.UntilAsync(() => camera.Clock.Runs(Shortest.TurnWait) || camera.Asks == 2, "The second");
        camera.Clock.Advance(LongStill - TimeSpan.FromSeconds(1));
        await camera.PassAsync(LongStill);

        Assert.That((await second).Jpeg.ToArray(), Is.EqualTo(StagedCamera.Picture));
        Assert.That((camera.Asks, camera.BusyAnswers), Is.EqualTo((2, 0)));
    }

    /// <summary>When the turn doesn't come free, a person hears that it is busy after 20 seconds, no sooner.</summary>
    [Test]
    public async Task ATurnThatNeverComesFree_IsGivenUpAfterTwentySeconds()
    {
        var never = TimeSpan.FromHours(1);
        var camera = new StagedCamera { OpeningTakes = never };
        var limits = Shortest with { Time = PhotoLimits.TimeRange.Most };
        var photographer = new EyePhotographer(camera.OpenAsync, limits, camera.Clock);
        using var stop = new CancellationTokenSource();
        var first = photographer.TakeAsync(stop.Token);
        await camera.UntilAsync(() => camera.Clock.Runs(never), "The opening that hangs");

        var second = photographer.TakeAsync(CancellationToken.None);
        await camera.UntilAsync(() => camera.Clock.CountSet(limits.TurnWait) == 2, "The second's wait");
        camera.Clock.Advance(TimeSpan.FromSeconds(19.9));
        var before = second.IsCompleted;
        camera.Clock.Advance(TimeSpan.FromSeconds(0.1));

        var failed = Assert.CatchAsync<PhotoFailedException>(() => second.WaitAsync(TimeSpan.FromSeconds(20)));
        Assert.That((before, failed!.Why), Is.EqualTo((false, PhotoFailure.CameraBusy)));
        await stop.CancelAsync();
        Assert.CatchAsync<OperationCanceledException>(() => first);
    }

    /// <summary>
    /// A photo is waited for or cut off after some seconds, and then another one holds the turn. After a wait the
    /// person hears that the camera is busy, never the seconds that are over, but a cut-off is told as that.
    /// </summary>
    [TestCase(false, PhotoFailure.CameraBusy)]
    [TestCase(true, PhotoFailure.CutOff)]
    public async Task ASecondAskWhoseTurnNeverComes_IsToldAsItIsNow(bool isCutOff, PhotoFailure told)
    {
        var never = TimeSpan.FromHours(1);
        var seconds = TimeSpan.FromSeconds(7);
        var camera = new StagedCamera { StillTakes = LongStill, BreaksOffAfter = seconds };
        if (!isCutOff) camera.Refusals.Enqueue(StagedCamera.RefusalWith(ToolRefusal.TooSoon, 7));
        var limits = Shortest with { Time = PhotoLimits.TimeRange.Most };
        var photographer = new EyePhotographer(camera.OpenAsync, limits, camera.Clock);
        using var stop = new CancellationTokenSource();

        // The other has the turn before the first asks again: during the wait, or as the still is cut off.
        var first = photographer.TakeAsync(CancellationToken.None);
        await camera.UntilAsync(() => camera.Clock.Runs(seconds), "The first's seconds");
        camera.OpeningTakes = never;
        var other = photographer.TakeAsync(stop.Token);
        await camera.UntilAsync(() => camera.Clock.CountSet(limits.TurnWait) == 2, "The other's wait");
        camera.Clock.Advance(seconds);
        await camera.UntilAsync(() => camera.Clock.Runs(never), "The opening that hangs");
        await camera.UntilAsync(() => camera.Clock.CountSet(limits.TurnWait) == 3, "The second ask's wait");
        camera.Clock.Advance(limits.TurnWait);

        var failed = Assert.CatchAsync<PhotoFailedException>(() => first.WaitAsync(TimeSpan.FromSeconds(20)));
        Assert.That((failed!.Why, failed.Said), Is.EqualTo((told, (string?)null)));
        await stop.CancelAsync();
        Assert.CatchAsync<OperationCanceledException>(() => other);
    }

    /// <summary>An ask that never ends, whatever it is told, keeps the turn for its 11 seconds and no longer.</summary>
    [Test]
    public async Task AnAskThatNeverEnds_GivesTheTurnBack()
    {
        var camera = new StagedCamera { HangsOnce = true };
        var photographer = new EyePhotographer(camera.OpenAsync, Shortest, camera.Clock);

        var first = photographer.TakeAsync(CancellationToken.None);
        await camera.UntilAsync(() => camera.Asks == 1, "The first ask");
        var second = photographer.TakeAsync(CancellationToken.None);
        await camera.UntilAsync(() => camera.Clock.CountSet(Shortest.TurnWait) == 2, "The second's wait");
        await camera.PassAsync(Shortest.UntilAnswered);

        Assert.That((await second.WaitAsync(TimeSpan.FromSeconds(20))).Jpeg.ToArray(),
            Is.EqualTo(StagedCamera.Picture));
        Assert.That(Assert.CatchAsync<PhotoFailedException>(() => first)!.Why, Is.EqualTo(PhotoFailure.TimedOut));
    }

    /// <summary>A person who asks goes before a photo by itself that waited for the turn before them.</summary>
    [Test]
    public async Task APersonsOwn_GoesBeforeOneByItselfThatWaitedFirst()
    {
        var still = TimeSpan.FromSeconds(1);
        var camera = new StagedCamera { StillTakes = still };
        var photographer = new EyePhotographer(camera.OpenAsync, Shortest, camera.Clock);
        var waited = new FreeGuard();

        var holding = TakeByItselfAsync(photographer);
        await camera.UntilAsync(() => camera.Clock.Runs(still), "The first still");
        var byItself = TakeByItselfAsync(photographer, waited);
        var persons = photographer.TakeAsync(CancellationToken.None);
        await camera.PassAsync(still);
        await camera.UntilAsync(() => camera.Stills.Count == 2 && camera.Clock.Runs(still), "The next still");
        Assert.That(waited.Looks, Is.Zero, "the next still is the person's");
        camera.Clock.Advance(still);
        await persons.WaitAsync(Patience);
        await camera.PassAsync(still);

        Assert.That((await holding is null, await byItself is null, camera.BusyAnswers),
            Is.EqualTo((false, false, 0)));
    }

    /// <summary>
    /// A person's photo that waits for the camera to have rested isn't overtaken by one by itself, which gets its turn
    /// once the person has theirs.
    /// </summary>
    [Test]
    public async Task APersonsOwnThatWaitsAndAsksAgain_IsNotOvertaken()
    {
        var rest = TimeSpan.FromSeconds(2);
        var camera = new StagedCamera();
        camera.Refusals.Enqueue(StagedCamera.RefusalWith(ToolRefusal.TooSoon, secondsLeft: 2));
        var photographer = new EyePhotographer(camera.OpenAsync, Shortest, camera.Clock);
        var waited = new FreeGuard();

        var persons = photographer.TakeAsync(CancellationToken.None);
        await camera.UntilAsync(() => camera.Clock.Runs(rest), "The rest");
        var byItself = TakeByItselfAsync(photographer, waited);
        Assert.That(waited.Looks, Is.Zero, "the person's photo is still on its way");
        camera.Clock.Advance(rest);
        await persons.WaitAsync(Patience);

        Assert.That((await byItself.WaitAsync(Patience) is null, waited.Looks), Is.EqualTo((false, 1)));
    }

    /// <summary>Behind a person whose photo takes longer, one by itself gives up in its own time.</summary>
    [Test]
    public async Task OneByItself_GivesUpBehindAPersonsOwn_InItsOwnTime()
    {
        var rest = TimeSpan.FromSeconds(10);
        var camera = new StagedCamera();
        camera.Refusals.Enqueue(StagedCamera.RefusalWith(ToolRefusal.TooSoon, secondsLeft: 10));
        var photographer = new EyePhotographer(camera.OpenAsync, Shortest, camera.Clock);

        var persons = photographer.TakeAsync(CancellationToken.None);
        await camera.UntilAsync(() => camera.Clock.Runs(rest), "The rest");
        var byItself = TakeByItselfAsync(photographer);
        camera.Clock.Advance(EventPhotoLimits.Default.UntilAsked);
        var failed = Assert.CatchAsync<PhotoFailedException>(() => byItself.WaitAsync(Patience));
        camera.Clock.Advance(rest - EventPhotoLimits.Default.UntilAsked);
        await persons.WaitAsync(Patience);

        Assert.That((failed!.Why, camera.Asks), Is.EqualTo((PhotoFailure.CameraBusy, 2)));
    }

    /// <summary>A photo for a movement, with the program's own times.</summary>
    private static Task<EyePhoto?> TakeByItselfAsync(EyePhotographer photographer, FreeGuard? guard = null) =>
        photographer.TakeByItselfAsync(EventPhotoLimits.Default.UntilAsked, EventPhotoLimits.Default.Try,
            guard ?? new FreeGuard(), CancellationToken.None);
}
