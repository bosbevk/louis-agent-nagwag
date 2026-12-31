using System.Runtime.CompilerServices;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;

namespace Nagwag.Packs.Watch.Movements.Keeping;

/// <summary>
/// The one way a watch's photo goes to the Looking agent. Whoever keeps photos hears of each one here, before it is
/// read, so one whose reading fails is kept too, and hears of those a person asks for.
/// </summary>
/// <param name="newest">Where the newest photo of the chat is held; left out, nowhere else.</param>
/// <param name="clock">The time; the computer's own when left out.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal sealed class PassedPhotos(NewestPhoto? newest = null, TimeProvider? clock = null)
{
    private readonly NewestPhoto _newest = newest ?? new NewestPhoto();
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    /// <summary>Those that were passed before, by the photo itself. It holds on to none of them.</summary>
    private readonly ConditionalWeakTable<EyePhoto, object> _passed = [];

    /// <summary>The newest event, and when its last turn began or its last photo was passed.</summary>
    private volatile Latest? _latest;

    /// <summary>What quiet's count was when the newest turn began.</summary>
    private int _quietChanges;

    /// <summary>Whether the person asked for quiet, in which no photo passes. The watch sets it.</summary>
    public Quietness Quiet { get; } = new();

    /// <summary>What keeps them; none where nobody does.</summary>
    public IPhotoKeeper? Keeper { get; set; }

    /// <summary>How long after its last sign an event still goes on, for a photo a person asks for.</summary>
    public TimeSpan OverAfter { get; init; }

    /// <summary>Has this keeper hear of the watch's photos, and of those a person asks this photographer for.</summary>
    public void KeepWith(IPhotoKeeper? keeper, EyePhotographer photographer)
    {
        Keeper = keeper;
        photographer.WhenAskedFor = KeepAskedFor;
    }

    /// <summary>A turn begins for this. A turn that goes on with a visit belongs to the event that began it.</summary>
    public void BeginTurn(bool isNewVisit, PhotoEvent now)
    {
        Volatile.Write(ref _quietChanges, Quiet.Changes);
        NoteSign(isNewVisit || _latest is not { During: var first } ? now : first with { By = first.By | now.By });
    }

    /// <summary>
    /// The photo as the Looking agent gets it, kept first. One that a stop came before, or quiet since the turn began,
    /// goes nowhere and isn't kept.
    /// </summary>
    public PictureToRead Pass(EyePhoto photo, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        // Quiet is asked itself, since the stop hears of it only a moment later.
        if (!Quiet.TryDo(Volatile.Read(ref _quietChanges), () => KeepOnce(photo)))
            throw new OperationCanceledException();

        return photo.ToPictureToRead();
    }

    /// <summary>Keeps a photo of the watch with the event that goes on, unless it was kept before.</summary>
    private void KeepOnce(EyePhoto photo)
    {
        if (!_passed.TryAdd(photo, this)) return;

        var taken = new OfferedPhoto(photo);
        _newest.Note(taken);
        var during = _latest?.During;
        if (during is not null) NoteSign(during);
        Keeper?.Keep(during ?? EventOf(photo), photo);
    }

    /// <summary>
    /// Keeps a photo a person asked for, once: with the event that goes on, and else as an event of its own.
    /// </summary>
    public void KeepAskedFor(EyePhoto photo)
    {
        if (!_passed.TryAdd(photo, this)) return;

        var during = _latest is { } latest && _clock.GetElapsedTime(latest.SignAt) < OverAfter
            ? latest.During
            : EventOf(photo);
        Keeper?.Keep(during with { IsAskedFor = true }, photo);
    }

    /// <summary>The Looking agent read a photo.</summary>
    public void NoteRead(WatchPhotoRead read)
    {
        if (read.Marks is { } marks) _newest.Mark(read.Photo, marks);
        Keeper?.NoteRead(read);
    }

    private void NoteSign(PhotoEvent during) => _latest = new Latest(during, _clock.GetTimestamp());

    /// <summary>An event with this one photo, which no sensor noticed.</summary>
    private PhotoEvent EventOf(EyePhoto photo) => new(photo.TakenAt ?? _clock.GetUtcNow(), NoticingSensors.None);

    /// <summary>An event and the steady clock's time of its last sign.</summary>
    private sealed record Latest(PhotoEvent During, long SignAt);
}
