using System.Runtime.CompilerServices;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Keeping.Counting;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Stills.Fixed;
using Nagwag.Packs.Watch.Spotting.Stills.Waiting;
using Nagwag.Packs.Watch.Spotting.Tracks;

namespace Nagwag.Packs.Watch.Movements.Keeping;

/// <summary>
/// The one way a watch's photo comes in and goes to the Looking agent. Whoever keeps photos has each one the moment it
/// comes, before anybody looks at it, and hears of those a person asks for.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal sealed class PassedPhotos
{
    private readonly NewestPhoto _newest;
    private readonly TimeProvider _clock;

    /// <summary>Those that were stored before, by the photo itself. It holds on to none of them.</summary>
    private readonly ConditionalWeakTable<EyePhoto, object> _stored = [];

    /// <summary>Those the Looking agent was given before, likewise, each with quiet's count at that time.</summary>
    private readonly ConditionalWeakTable<EyePhoto, StrongBox<int>> _passed = [];

    /// <summary>The newest event, and when its last turn began or its last photo came.</summary>
    private volatile Latest? _latest;

    /// <summary>The event of what was lost and isn't told yet.</summary>
    private volatile PhotoEvent? _lostDuring;

    /// <summary>What quiet's count was when the newest turn began.</summary>
    private int _quietChanges;

    /// <summary>One that nothing came in to yet.</summary>
    /// <param name="newest">Where the newest photo of the chat is held; left out, nowhere else.</param>
    /// <param name="clock">The time; the computer's own when left out.</param>
    public PassedPhotos(NewestPhoto? newest = null, TimeProvider? clock = null)
    {
        (_newest, _clock) = (newest ?? new NewestPhoto(), clock ?? TimeProvider.System);
        // The person who asked for quiet hears of what was lost once it is over.
        Losses = new LossBook(_clock) { WhenOver = TellLost, MustWait = () => Quiet.IsNow };
        Disk = new DiskWait(_clock);
    }

    /// <summary>Whether the person asked for quiet, in which no photo comes in or passes. The watch sets it.</summary>
    public Quietness Quiet { get; } = new();

    /// <summary>Counts the watch's photos and what was lost of them.</summary>
    public LossBook Losses { get; }

    /// <summary>Counts those of them that are kept and that no look was given.</summary>
    public UnreadPhotos Unread { get; } = new();

    /// <summary>How the photos fared so far.</summary>
    public PhotoCount Count => Losses.Count with { NotLooked = Unread.Count };

    /// <summary>What keeps them; none where nobody does.</summary>
    public IPhotoKeeper? Keeper { get; set; }

    /// <summary>What looks at each photo that comes in, those a person asks for too; none without a finder.</summary>
    public PhotosForTheFinder? Finder
    {
        get;
        set
        {
            field = value;
            value?.FindFile = photo => Keeper?.FindFile(photo);
            value?.Keep = (photo, spotted) => Keeper?.NoteFound(photo, FoundInPhoto.Of(spotted));
        }
    }

    /// <summary>Tells the person what was lost in an event, once it is over; none while nobody is there.</summary>
    public Action<PhotoEvent, IReadOnlyList<PhotoLoss>>? WhenLost { get; set; }

    /// <summary>How long after its last sign an event still goes on, for a photo a person asks for.</summary>
    public TimeSpan OverAfter { get; init; }

    /// <summary>Gives the marks of the newest photo while no reading has marked it yet.</summary>
    public Func<EyePhoto, LabelledMarks?>? FindMarks { set => _newest.FindMarks = value; }

    private DiskWait Disk { get; }

    /// <summary>
    /// Has this keeper hear of the watch's photos, those it takes one at a time among them, and of those a person asks
    /// this photographer for.
    /// </summary>
    public void KeepWith(IPhotoKeeper? keeper, EyePhotographer photographer)
    {
        Keeper = keeper;
        photographer.WhenAskedFor = KeepAskedFor;
        photographer.FindStore = () => new SinglePhoto(this, Quiet.Changes);
    }

    /// <summary>
    /// Has this spotter look at each photo where no watch does, so one that opens by itself or is asked for is looked
    /// at too.
    /// </summary>
    public void FindWith(FittedSpotter? spotter)
    {
        if (Finder is not null || spotter is null) return;

        var book = new StillBook(spotter.Spotter, new LocalTracker(spotter.Limits.Tracks, _clock), _clock)
        { FixedAnimals = new FixedAnimals(spotter.Limits.FixedAnimals) };
        Finder = new PhotosForTheFinder(book, _clock);
    }

    /// <summary>
    /// A turn begins for this. A turn that goes on with a visit belongs to the event that began it, until it is quiet
    /// again.
    /// </summary>
    public void BeginTurn(bool isNewVisit, PhotoEvent now)
    {
        if (isNewVisit || _latest is null) Losses.TellNow();
        Volatile.Write(ref _quietChanges, Quiet.Changes);
        NoteSign(isNewVisit || _latest is not { During: var first } ? now : first with { By = first.By | now.By });
    }

    /// <summary>
    /// It is quiet again, so whatever comes from now on is of another event, also while the watch still remembers the
    /// visit and who was in it.
    /// </summary>
    public void EndEvent() => _latest = null;

    /// <summary>
    /// Stores a photo that has just come in, before anybody looks at it, and waits for the disk while that isn't too
    /// slow. It is false for one that quiet came before, which goes nowhere and counts as nothing.
    /// </summary>
    /// <param name="photo">The photo.</param>
    /// <param name="quietChanges">Quiet's count when the watch it belongs to began.</param>
    /// <param name="stop">Ends the wait, and never takes the photo back.</param>
    public async Task<bool> StoreAsync(EyePhoto photo, int quietChanges, CancellationToken stop)
    {
        var written = Task.CompletedTask;
        if (!Quiet.TryDo(quietChanges, () => written = StoreOnce(photo))) return false;

        await Disk.WaitAsync(written, stop).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// The photo as the Looking agent gets it, stored before. One that a stop came before, or quiet since its watch or
    /// its turn began, goes nowhere.
    /// </summary>
    /// <param name="photo">The photo.</param>
    /// <param name="stop">The stop of whoever wants it read.</param>
    /// <param name="quietChanges">Quiet's count when its watch began; left out, when the newest turn did.</param>
    public PictureToRead Pass(EyePhoto photo, CancellationToken stop, int? quietChanges = null)
    {
        stop.ThrowIfCancellationRequested();
        // Quiet is asked itself, since the stop hears of it only a moment later.
        var since = quietChanges ?? Volatile.Read(ref _quietChanges);
        if (!Quiet.TryDo(since, () => NotePassed(photo, since)))
            throw new OperationCanceledException();

        return photo.ToPictureToRead();
    }

    /// <summary>
    /// Throws when a part of this photo may not go to the Looking agent any more: a stop came, or quiet since the photo
    /// was passed.
    /// </summary>
    public void CheckStill(EyePhoto photo, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        if (!_passed.TryGetValue(photo, out var since) || !Quiet.TryDo(since.Value, static () => { }))
            throw new OperationCanceledException();
    }

    /// <summary>
    /// Keeps a photo a person asked for, once: with the event that goes on, and else as an event of its own.
    /// </summary>
    public void KeepAskedFor(EyePhoto photo)
    {
        if (!_stored.TryAdd(photo, this)) return;

        // The person may ask at any time, so it begins no news of its own.
        Finder?.Add(photo, isNews: false);

        var during = _latest is { } latest && _clock.GetElapsedTime(latest.SignAt) < OverAfter
            ? latest.During
            : EventOf(photo);
        _ = Keeper?.KeepAsync(during with { IsAskedFor = true }, photo);
    }

    /// <summary>A photo was read, or only searched for people. A verdict with neither isn't kept.</summary>
    public void NoteRead(WatchPhotoRead read)
    {
        if (read is { HasNoReading: true, Found: null }) return;

        if (read.Marks is { } marks) _newest.Mark(read.Photo, marks);
        Keeper?.NoteRead(read);
    }

    /// <summary>
    /// Keeps the scene a look at this photo left, by the rule of the photo itself: quiet that came since stops it.
    /// </summary>
    /// <param name="photo">The photo, which was passed before.</param>
    /// <param name="draw">Draws the scene, which is asked only where somebody keeps it.</param>
    public void KeepScene(EyePhoto photo, Func<PhotoScene> draw)
    {
        if (Keeper is not { } keeper || !_passed.TryGetValue(photo, out var since)) return;

        var scene = draw();
        Quiet.TryDo(since.Value, () => keeper.KeepScene(scene));
    }

    /// <summary>Photos of the watch were lost, those <see cref="LossBook.NoteTaken"/> has counted.</summary>
    public void NoteLost(PhotoLoss loss)
    {
        _lostDuring ??= _latest?.During ?? new PhotoEvent(loss.At, NoticingSensors.None);
        Losses.NoteLost(loss);
    }

    /// <summary>Hands a photo to the keeper with the event that goes on, unless it was before.</summary>
    private Task StoreOnce(EyePhoto photo)
    {
        if (!_stored.TryAdd(photo, this)) return Task.CompletedTask;

        Losses.NoteTaken(1);
        Finder?.Add(photo, isNews: true);
        var during = _latest?.During;
        if (during is not null) NoteSign(during);
        return Keeper is { } keeper
            ? NoteOutcomeAsync(photo, keeper.KeepAsync(during ?? EventOf(photo), photo))
            : Task.CompletedTask;
    }

    /// <summary>Counts the photo as lost when it never got to the disk.</summary>
    private async Task NoteOutcomeAsync(EyePhoto photo, Task<LossCause?> keeping)
    {
        if (await keeping.ConfigureAwait(false) is not { } cause) return;

        Unread.LeaveOut(photo);
        NoteLost(PhotoLoss.Of(cause, _clock.GetUtcNow()));
    }

    /// <summary>The Looking agent gets this one, which makes it the newest it was given.</summary>
    private void NotePassed(EyePhoto photo, int quietChanges)
    {
        // Whoever has no way in of its own, such as a test's camera, still never has one read that isn't stored.
        _ = StoreOnce(photo);
        Unread.LeaveOut(photo);
        if (_passed.TryAdd(photo, new StrongBox<int>(quietChanges))) _newest.Note(new OfferedPhoto(photo));
    }

    /// <summary>What was lost in the event that is over goes to the keeper and to the person.</summary>
    private void TellLost(IReadOnlyList<PhotoLoss> losses)
    {
        var during = _lostDuring ?? new PhotoEvent(losses[0].At, NoticingSensors.None);
        _lostDuring = null;
        Keeper?.NoteLost(during, losses);
        WhenLost?.Invoke(during, losses);
    }

    private void NoteSign(PhotoEvent during) => _latest = new Latest(during, _clock.GetTimestamp());

    /// <summary>An event with this one photo, which no sensor noticed.</summary>
    private PhotoEvent EventOf(EyePhoto photo) => new(photo.TakenAt ?? _clock.GetUtcNow(), NoticingSensors.None);

    /// <summary>An event and the steady clock's time of its last sign.</summary>
    private sealed record Latest(PhotoEvent During, long SignAt);

    /// <summary>One photo the camera is asked for by itself, with quiet's count as it was asked.</summary>
    private sealed class SinglePhoto(PassedPhotos all, int quietChanges) : IPhotoStore
    {
        /// <inheritdoc />
        public Task StoreAsync(EyePhoto photo, CancellationToken stop) => all.StoreAsync(photo, quietChanges, stop);

        /// <inheritdoc />
        public void NoteLost(LossCause why) => all.Quiet.TryDo(quietChanges, () =>
        {
            all.Losses.NoteTaken(1);
            all.NoteLost(PhotoLoss.Of(why, all._clock.GetUtcNow()));
        });
    }
}
