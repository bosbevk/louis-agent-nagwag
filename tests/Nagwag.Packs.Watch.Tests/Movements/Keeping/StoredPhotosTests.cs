using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Asking;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Tests.Movements.Waking;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Testing.Clocks;

namespace Nagwag.Packs.Watch.Tests.Movements.Keeping;

/// <summary>
/// Each photo of a watch is stored as it comes in, never after quiet, and each one that is lost is counted and told
/// once with its reason.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class StoredPhotosTests
{
    private readonly DeadlineClock _clock = new(EventPhotosRig.Began);
    private readonly NotedPhotos _disk = new();
    private readonly List<PhotoLoss> _told = [];
    private readonly PassedPhotos _passed;

    /// <summary>One in whose event nothing came yet.</summary>
    public StoredPhotosTests()
    {
        _passed = new PassedPhotos(clock: _clock) { Keeper = _disk, WhenLost = (_, losses) => _told.AddRange(losses) };
        _passed.BeginTurn(isNewVisit: true, new PhotoEvent(EventPhotosRig.Began, NoticingSensors.Radar));
    }

    /// <summary>
    /// After quiet nothing is stored, neither while it lasts nor when it is over again for a watch that began before
    /// it. Such a photo is neither taken nor lost.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AfterQuiet_NothingIsStoredOrCounted(bool isStillQuiet)
    {
        var before = _passed.Quiet.Changes;
        Assert.That(await _passed.StoreAsync(Photo(), before, CancellationToken.None), Is.True);
        _passed.Quiet.Set(true);
        if (!isStillQuiet) _passed.Quiet.Set(false);
        // A newer look begins, which must not let the old watch's photos in.
        _passed.BeginTurn(isNewVisit: false, new PhotoEvent(EventPhotosRig.Began, NoticingSensors.Radar));

        Assert.That(await _passed.StoreAsync(Photo(), before, CancellationToken.None), Is.False);
        Assert.Throws<OperationCanceledException>(() => _passed.Pass(Photo(), CancellationToken.None, before));
        Assert.That((_disk.Kept.Count, _passed.Losses.Count), Is.EqualTo((1, new PhotoCount(1, 0, null, false))));
    }

    /// <summary>A photo is stored and counted once, however it goes on from there.</summary>
    [Test]
    public async Task APhoto_IsStoredOnce()
    {
        var photo = Photo();
        await _passed.StoreAsync(photo, 0, CancellationToken.None);
        await _passed.StoreAsync(photo, 0, CancellationToken.None);
        _passed.Pass(photo, CancellationToken.None);

        Assert.That((_disk.Kept.Count, _passed.Losses.Count.Taken), Is.EqualTo((1, 1L)));
    }

    /// <summary>
    /// A full disk is told once for the whole event, when the photos are over, and the count has it at once. The
    /// event's own notes have it too.
    /// </summary>
    [Test]
    public async Task AFullDisk_IsCounted_AndToldOnceAtTheEnd()
    {
        _passed.Losses.BeginTaking();
        await _passed.StoreAsync(Photo(), 0, CancellationToken.None);
        _disk.Write = () => Task.FromResult<LossCause?>(LossCause.DiskFull);
        for (var photo = 0; photo < 8; photo++) await _passed.StoreAsync(Photo(), 0, CancellationToken.None);
        var before = _told.Count;
        _passed.Losses.EndTaking();

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.Zero);
            Assert.That(_told.Select(loss => (loss.Cause, loss.Photos)),
                Is.EqualTo(new[] { (LossCause.DiskFull, 8L) }));
            Assert.That(_passed.Losses.Count, Is.EqualTo(new PhotoCount(9, 8, LossCause.DiskFull, false)));
            Assert.That(_disk.Lost.Single().During.At, Is.EqualTo(EventPhotosRig.Began));
        });
    }

    /// <summary>
    /// Whoever brings a photo waits for a slow disk, so the rest stays with the Eye. One that hangs holds them up once,
    /// for five seconds, and the photos after it go on to the queue here.
    /// </summary>
    [Test]
    public async Task ASlowDisk_IsWaitedFor_AndAHangingOneOnlyOnce()
    {
        var write = new TaskCompletionSource<LossCause?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _disk.Write = () => write.Task;
        var slow = _passed.StoreAsync(Photo(), 0, CancellationToken.None);
        Assert.That(slow.IsCompleted, Is.False);
        _clock.Advance(TimeSpan.FromSeconds(5));
        Assert.That(await slow.WaitAsync(TimeSpan.FromSeconds(20)), Is.True);

        Assert.That(_passed.StoreAsync(Photo(), 0, CancellationToken.None).IsCompleted, Is.True);
        Assert.That((_disk.Kept.Count, _passed.Losses.Count.Lost), Is.EqualTo((2, 0L)));
    }

    /// <summary>
    /// A loss with no stream of photos is told half a minute after the last one, and never while the person has asked
    /// for quiet.
    /// </summary>
    [Test]
    public void ALossOfSinglePhotos_IsToldALittleLater_AndNotInQuiet()
    {
        _passed.NoteLost(PhotoLoss.Of(LossCause.Network, _clock.GetUtcNow()));
        _clock.Advance(TimeSpan.FromSeconds(20));
        _passed.NoteLost(PhotoLoss.Of(LossCause.Network, _clock.GetUtcNow()));
        _passed.Quiet.Set(true);
        _clock.Advance(TimeSpan.FromSeconds(30));
        var inQuiet = _told.Count;
        _passed.Quiet.Set(false);
        _clock.Advance(TimeSpan.FromSeconds(30));

        Assert.That((inQuiet, _told.Single().Photos), Is.EqualTo((0, 2L)));
    }

    /// <summary>
    /// A single photo of the watch is stored before whoever asked for it has it. One the Eye took and that got lost on
    /// its way is counted, and one the camera refused is not.
    /// </summary>
    [Test]
    public async Task ASinglePhoto_IsStoredOnArrival_AndCountedWhenItGetsLost()
    {
        var camera = new StagedCamera();
        var photographer = new EyePhotographer(camera.OpenAsync, PhotoLimits.Default, camera.Clock);
        _passed.KeepWith(_disk, photographer);

        var photo = await photographer.TakeByItselfAsync(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5),
            new OpenGuard(), CancellationToken.None);

        Assert.That(_disk.Kept.Single(), Is.SameAs(photo));
        var asks = new CountedAsks(new OpenGuard());
        Assert.That(asks.FindLoss(PhotoFailure.EyeLost), Is.Null, "nothing was asked yet");
        asks.NoteAsked();
        Assert.That((asks.FindLoss(PhotoFailure.EyeLost), asks.FindLoss(PhotoFailure.Refused)),
            Is.EqualTo(((LossCause?)LossCause.Network, (LossCause?)null)));
    }

    private static EyePhoto Photo() => new(new byte[] { 1, 2, 3 }, "") { TakenAt = EventPhotosRig.Began };

    /// <summary>A guard that lets every photo through.</summary>
    private sealed class OpenGuard : IAskGuard
    {
        /// <inheritdoc />
        public Task<bool> MayAskAsync(CancellationToken ending) => Task.FromResult(true);

        /// <inheritdoc />
        public void NoteAsked()
        {
        }

        /// <inheritdoc />
        public void NoteNoStill()
        {
        }
    }
}
