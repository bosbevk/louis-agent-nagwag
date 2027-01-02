using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Describing;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Tests.Movements.Waking;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed;
using Nagwag.Packs.Watch.Tests.Photos.Asking;

namespace Nagwag.Packs.Watch.Tests.Movements.Keeping;

/// <summary>
/// Which photos of a watch are handed over to be kept: each one the Looking agent was given, once, and never one it
/// wasn't given. Also which one is the newest, for a person who asks to see it.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class PassedPhotosTests : IPhotoKeeper
{
    private readonly List<(PhotoEvent During, EyePhoto Photo)> _kept = [];
    private readonly List<PhotoScene> _scenes = [];

    /// <inheritdoc />
    Task<LossCause?> IPhotoKeeper.KeepAsync(PhotoEvent during, EyePhoto photo)
    {
        _kept.Add((during, photo));
        return Task.FromResult<LossCause?>(null);
    }

    /// <inheritdoc />
    void IPhotoKeeper.NoteRead(WatchPhotoRead read)
    {
    }

    /// <inheritdoc />
    void IPhotoKeeper.NoteLost(PhotoEvent during, IReadOnlyList<PhotoLoss> losses)
    {
    }

    /// <inheritdoc />
    void IPhotoKeeper.KeepScene(PhotoScene scene) => _scenes.Add(scene);

    /// <summary>
    /// Each look's scene is kept with its photo in every form, though the AI gets text alone, and only the person's
    /// drawing has the background.
    /// </summary>
    [Test]
    public async Task EachLooksScene_IsKeptInEveryForm()
    {
        await using var visit = new FollowRig(most: WakeLimits.Default with
        {
            Scene = new SceneSetup([SceneForm.Text]) { Background = Yard.Background }
        });
        visit.Rig.Passed.Keeper = this;
        await visit.LookAsync();
        visit.Show(FollowRig.AMan());
        await visit.LookAsync();

        var scene = _scenes[^1];
        Assert.That(_scenes.Select(one => one.CaptureSequence),
            Is.EqualTo(_kept.Select(one => one.Photo.CaptureSequence)));
        Assert.That(scene.IsMaybe, Is.False);
        Assert.That(scene.Json, Does.StartWith("{\"place\":").And.Contain("P1"));
        Assert.That(scene.Text, Does.Contain("PEOPLE\nP1: sure"));
        Assert.That(scene.ForPerson,
            Does.Contain("water-tank").And.Not.Contain("P1").And.Not.Contain("first seen"));
        Assert.That(scene.ForModel, Does.Contain("P1").And.Not.Contain("water-tank").And.Not.Contain("background"));
    }

    /// <summary>
    /// Every look's photo is kept with the event that began the visit, one of nobody and one whose reading failed too,
    /// each once although two readers got the first.
    /// </summary>
    [Test]
    public async Task EachPhotoOfAVisit_IsKeptOnce_AlsoWhenItsReadingFails()
    {
        await using var visit = new FollowRig();
        visit.Rig.Passed.Keeper = this;
        await visit.LookAsync();
        visit.Fail(new IOException());
        visit.Rig.MoveAfterSeconds(3);
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 2, "The second reading");

        Assert.Multiple(() =>
        {
            Assert.That(_kept, Has.Count.EqualTo(visit.Reader.Asks.Count).And.Count.EqualTo(2));
            Assert.That(_kept.Select(one => one.During.At).Distinct().Count(), Is.EqualTo(1));
            Assert.That(_kept[0].During.By, Is.Not.EqualTo(NoticingSensors.None));
        });
    }

    /// <summary>A photo that was still on its way when quiet was asked for goes to no model, and isn't kept.</summary>
    [Test]
    public async Task APhotoThatCameInQuiet_IsNotKept()
    {
        await using var visit = new FollowRig();
        visit.Rig.Passed.Keeper = this;
        var still = TimeSpan.FromSeconds(3);
        visit.Camera.StillTakes = still;

        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Rig.Clock.Runs(still), "The still");
        visit.Rig.Watch.SetQuiet(true);
        visit.Rig.Clock.Advance(still);
        await visit.UntilEndedAsync("quiet was asked for", 1);

        Assert.That((_kept.Count, visit.Reader.Asks.Count), Is.EqualTo((0, 0)));
    }

    /// <summary>
    /// Quiet stops a photo that lands before the look's or the burst's own stop has heard of it, also when quiet is
    /// lifted again by then. It goes to no model and isn't kept.
    /// </summary>
    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task APhotoThatLandsBeforeTheStopHearsOfQuiet_GoesNowhere(bool isOfABurst, bool isLifted)
    {
        await using var burst = new PacketBurstRig();
        var (visit, still) = (burst.Follow, TimeSpan.FromMilliseconds(70));
        visit.Rig.Passed.Keeper = this;
        if (isOfABurst)
        {
            await burst.MoveAsync();
            await burst.PassAsync(5);
            await burst.UntilPausedAsync();
        }

        // The sensors still notice something during a burst, so a look of its own follows once quiet is lifted.
        var allowed = (isOfABurst, isLifted) switch
        {
            (true, true) => 2,
            (true, false) => 1,
            _ => 0
        };
        visit.Camera.StillTakes = still;
        if (isOfABurst) await burst.PassAsync(1);
        else visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Rig.Clock.Runs(still), "The still on its way");
        // Whoever hears of quiet last is told first, so this one keeps every stop waiting.
        using var stopsMayHear = new ManualResetEventSlim();
        using var first = visit.Rig.Passed.Quiet.Hushed.Register(stopsMayHear.Wait);
        try
        {
            visit.Rig.Watch.SetQuiet(true);
            visit.Camera.StillTakes = TimeSpan.Zero;
            if (isLifted) visit.Rig.Watch.SetQuiet(false);
            if (allowed == 2) await visit.Rig.UntilAsync(() => visit.Rig.TurnsCounted == allowed, "The next look");
            visit.Rig.Clock.Advance(still);
            await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count > allowed ||
                (visit.CountEnds("quiet was asked for") > 0 && visit.Reader.Asks.Count == allowed), "The photo's end");
        }
        finally
        {
            stopsMayHear.Set();
        }

        // Every still is kept as it comes in, but for the one that landed after quiet.
        Assert.That((_kept.Count, visit.Reader.Asks.Count), Is.EqualTo((visit.Camera.Asks - 1, allowed)));
        if (allowed == 2) Assert.That(visit.Camera.Asks, Is.EqualTo(9), "the next look took a photo of its own");
    }

    /// <summary>
    /// A photo that quiet came over while it was read leaves no scene, also when quiet is lifted again by the time its
    /// reading is there.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task APhotoThatQuietCameOver_LeavesNoScene(bool isLifted)
    {
        var (read, taken) = (new TaskCompletionSource(), new TaskCompletionSource());
        await using var visit = new FollowRig(recordTestRead: _ => taken.TrySetResult());
        visit.Rig.Passed.Keeper = this;
        visit.ShowAfter(read.Task, FollowRig.AMan());
        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 1, "The reading on its way");
        // Whoever hears of quiet last is told first, so this one keeps every stop waiting.
        using var stopsMayHear = new ManualResetEventSlim();
        using var first = visit.Rig.Passed.Quiet.Hushed.Register(stopsMayHear.Wait);
        try
        {
            visit.Rig.Watch.SetQuiet(true);
            if (isLifted) visit.Rig.Watch.SetQuiet(false);
            read.SetResult();
            // This is told of right after the scene is drawn.
            await taken.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }
        finally
        {
            stopsMayHear.Set();
        }

        Assert.That(_scenes.Select(one => one.CaptureSequence),
            Has.None.EqualTo(_kept[0].Photo.CaptureSequence));
    }

    /// <summary>
    /// The same holds for the photos of the Eye's own queue: the packet that is full right after quiet was asked for
    /// goes to no model, also when quiet is lifted again by then.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task AStreamedPacketThatIsFullBeforeTheStopHearsOfQuiet_GoesNowhere(bool isLifted)
    {
        await using var stream = new StreamRig();
        var visit = stream.Follow;
        visit.Rig.Passed.Keeper = this;
        await stream.MoveAsync();
        await stream.TakeAsync(6);
        var looks = isLifted ? 2 : 1;
        // Whoever hears of quiet last is told first, so this one keeps every stop waiting.
        using var stopsMayHear = new ManualResetEventSlim();
        using var first = visit.Rig.Passed.Quiet.Hushed.Register(stopsMayHear.Wait);
        try
        {
            visit.Rig.Watch.SetQuiet(true);
            if (isLifted) visit.Rig.Watch.SetQuiet(false);
            // Once quiet is lifted the sensors still notice something, so a look of its own follows.
            await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == looks, "The next look");
            stream.Queue.Take();
            visit.Rig.Clock.Advance(TimeSpan.FromMilliseconds(500));
            await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count > looks ||
                stream.Ends.Any(end => end.Contains("quiet was asked for", StringComparison.Ordinal)), "Its end");
        }
        finally
        {
            stopsMayHear.Set();
        }

        Assert.That((_kept.Count, visit.Reader.Asks.Count, visit.Camera.Asks), Is.EqualTo((looks + 6, looks, looks)),
            "the six before quiet are kept, and the seventh never");
    }

    /// <summary>One photo is kept once however often it is passed, and one that a stop came before never is.</summary>
    [Test]
    public void APhotoPassedAgain_IsNotKeptAgain_NorOneThatWasStopped()
    {
        var passed = new PassedPhotos { Keeper = this };
        var photo = Photo(1);

        passed.Pass(photo, CancellationToken.None);
        passed.Pass(photo, CancellationToken.None);

        Assert.Throws<OperationCanceledException>(() => passed.Pass(Photo(2), new CancellationToken(canceled: true)));
        Assert.That(_kept.Select(one => one.Photo), Is.EqualTo(new[] { photo }));
    }

    /// <summary>
    /// A photo the person asks for is kept once, as an event of its own, also when nothing reads it. Opened again, or
    /// given to the Looking agent afterwards, it isn't kept again.
    /// </summary>
    [Test]
    public async Task APhotoTheyAskFor_IsKeptOnce()
    {
        var (screen, camera) = (new KeptScreen(), new StagedCamera());
        var photographer = PhotographerAt(camera);
        var opener = new PhotoOpener(screen);
        var passed = new PassedPhotos(opener.Newest);
        passed.KeepWith(this, photographer);

        await new PhotoTools(photographer, screen, opener: opener).ShowPhoto(CancellationToken.None);
        var atHand = new PhotosAtHand(opener, () => null, keepsForQuestion: true);
        await atHand.OpenAsync(atHand.FindNewest()!.Value.Photo, CancellationToken.None);
        passed.Pass(screen.Handed[0], CancellationToken.None);

        Assert.That(screen.Handed, Has.Count.EqualTo(2));
        Assert.That(_kept.Select(one => one.Photo), Is.EqualTo(new[] { screen.Handed[0] }));
        Assert.That((_kept[0].During.IsAskedFor, _kept[0].During.By), Is.EqualTo((true, NoticingSensors.None)));
    }

    /// <summary>With photos off, having the view described takes no photo, so nothing is kept.</summary>
    [Test]
    public async Task WithPhotosOff_NothingIsKept()
    {
        var (screen, camera) = (new KeptScreen(), new StagedCamera());
        var photographer = PhotographerAt(camera);
        new PassedPhotos().KeepWith(this, photographer);
        var tools = new ViewTools(photographer, screen, reader: null, () => true,
            new PeopleInThisChat(PeopleLimits.Default));

        await tools.DescribeView(CancellationToken.None);

        Assert.That((camera.Stills.Count, _kept.Count), Is.EqualTo((0, 0)));
    }

    /// <summary>
    /// While an event goes on a photo they ask for is kept with it. Once nothing came of it for a while, the photo is
    /// an event of its own, and the watch's own photos stay unmarked.
    /// </summary>
    [Test]
    public void APhotoTheyAskFor_GoesWithTheEventThatGoesOn()
    {
        var clock = new FakeTimeProvider(EventPhotosRig.Began);
        var passed = new PassedPhotos(clock: clock) { Keeper = this, OverAfter = TimeSpan.FromMinutes(1) };
        var noticed = new PhotoEvent(EventPhotosRig.Began, NoticingSensors.Radar);
        passed.BeginTurn(isNewVisit: true, noticed);

        clock.Advance(TimeSpan.FromSeconds(50));
        passed.Pass(Photo(50), CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(59));
        passed.KeepAskedFor(Photo(109));
        clock.Advance(TimeSpan.FromSeconds(1));
        passed.KeepAskedFor(Photo(110));

        Assert.That(_kept.Select(one => one.During), Is.EqualTo(new[]
        {
            noticed, noticed with { IsAskedFor = true },
            new PhotoEvent(EventPhotosRig.Began.AddSeconds(110), NoticingSensors.None) { IsAskedFor = true }
        }));
    }

    /// <summary>
    /// A person who asks gets the newest photo, which shows nobody and was never offered. Asking for somebody finds the
    /// newest that was told of with a person in it, and none when there is none.
    /// </summary>
    [Test]
    public async Task TheNewestPhoto_IsAtHand_AndSoIsTheNewestWithSomebody()
    {
        var screen = new KeptScreen();
        var offered = new OfferedPhotos(WakeLimits.Default, screen);
        var opener = new PhotoOpener(screen);
        var atHand = new PhotosAtHand(opener, () => offered, keepsForQuestion: true);
        var passed = new PassedPhotos(opener.Newest);
        Assert.That((atHand.FindNewest(), atHand.FindSomebody()), Is.EqualTo((((OfferedPhoto, DateTimeOffset)?)null,
            ((OfferedPhoto, DateTimeOffset)?)null)));

        var (man, nobody) = (Photo(1), Photo(2));
        passed.Pass(man, CancellationToken.None);
        offered.TryKeep(new OfferedPhoto(man) { People = PeopleSeen.One });
        passed.Pass(nobody, CancellationToken.None);
        offered.TryKeep(new OfferedPhoto(nobody) { People = PeopleSeen.None });
        // One that comes late never takes the newest's place.
        passed.Pass(Photo(1), CancellationToken.None);

        Assert.That(atHand.FindNewest()?.Photo.Photo, Is.SameAs(nobody));
        Assert.That(atHand.FindSomebody()?.Photo.Photo, Is.SameAs(man));

        await atHand.OpenAsync(atHand.FindNewest()!.Value.Photo, CancellationToken.None);
        Assert.That(screen.Handed, Is.EqualTo(new[] { nobody }));
    }

    private static EyePhotographer PhotographerAt(StagedCamera camera) =>
        new(camera.OpenAsync, PhotoLimits.Default, camera.Clock);

    private static EyePhoto Photo(long number) => new(new byte[] { 1, 2, 3 }, "")
    {
        CaptureSequence = number,
        TakenAt = EventPhotosRig.Began.AddSeconds(number)
    };
}
