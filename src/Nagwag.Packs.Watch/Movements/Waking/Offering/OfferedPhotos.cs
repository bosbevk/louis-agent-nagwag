using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Movements.Waking.Offering;

/// <summary>
/// The photos the person was offered, for as long as the chat runs: they may sleep, and ask in the morning. They are
/// in memory, and the usual chat writes a photo only once the person asks to see it. Its marks go on a copy.
/// </summary>
/// <param name="limits">How many are kept and how large they may be together. The oldest goes first.</param>
/// <param name="screen">Where the person sees one.</param>
/// <param name="opener">
/// What opens one, the same one as for the photos they ask for themselves, so no marks follow over one of those; left
/// out, one of its own.
/// </param>
internal sealed class OfferedPhotos(WakeLimits limits, IPhotoScreen screen, PhotoOpener? opener = null)
{
    private readonly PhotoOpener _opener = opener ?? new PhotoOpener(screen);
    private readonly Lock _gate = new();

    /// <summary>They, the oldest first.</summary>
    private readonly List<OfferedPhoto> _photos = [];

    private long _bytes;

    /// <summary>The one offered last, with its marks; none when none was.</summary>
    public OfferedPhoto? LastOffer { get; private set; }

    /// <summary>What the photo they opened last is found by, also once it was let go; none until one was.</summary>
    public Guid? LastOpenedId => _opener.LastId;

    /// <summary>That photo as it was taken.</summary>
    public EyePhoto? Last => LastOffer?.Photo;

    /// <summary>How many are kept.</summary>
    public int Count
    {
        get
        {
            lock (_gate) return _photos.Count;
        }
    }

    /// <summary>
    /// Keeps this photo as the newest, and lets go of the oldest that no longer fit beside it. It says no to one that
    /// can't be offered: no photo opens on this computer, or it is larger than all of them may be together. The same
    /// photo offered again keeps the boxes and the count it had, where the new offer has fewer.
    /// </summary>
    public bool TryKeep(OfferedPhoto offered)
    {
        var photo = offered.Photo;
        if (screen.WhyNot() is not null || photo.Jpeg.Length > limits.PhotoBytes) return false;

        lock (_gate)
        {
            // The first word may have offered this very photo, with boxes that a later reading of it lacks.
            var kept = _photos.FindLast(earlier => ReferenceEquals(earlier.Photo, photo)) is { } first
                ? offered.KeepFrom(first)
                : offered;
            _photos.Add(kept);
            LastOffer = kept;
            _bytes += photo.Jpeg.Length;
            while (_photos.Count > limits.PhotosKept || _bytes > limits.PhotoBytes)
            {
                _bytes -= _photos[0].Photo.Jpeg.Length;
                _photos.RemoveAt(0);
            }

            return true;
        }
    }

    /// <summary>Whether this very photo is kept.</summary>
    public bool Has(EyePhoto photo)
    {
        lock (_gate) return _photos.Exists(kept => ReferenceEquals(kept.Photo, photo));
    }

    /// <summary>The kept one with this id; none once it was let go.</summary>
    public OfferedPhoto? Find(Guid id)
    {
        lock (_gate) return _photos.FirstOrDefault(kept => kept.Id == id);
    }

    /// <summary>The newest kept one that shows somebody; none when none does.</summary>
    public OfferedPhoto? FindSomebody()
    {
        lock (_gate) return _photos.FindLast(kept => kept.ShowsSomebody);
    }

    /// <summary>The newest offer of this very photo; none when it wasn't offered, or was let go.</summary>
    public OfferedPhoto? FindOffer(EyePhoto photo)
    {
        lock (_gate) return _photos.FindLast(kept => ReferenceEquals(kept.Photo, photo));
    }

    /// <summary>Opens the last one on the person's screen, and says when it can't be.</summary>
    public Task<OpenedPhoto> TryShowLastAsync(CancellationToken cancellationToken) =>
        LastOffer is { } offered
            ? TryShowAsync(offered, cancellationToken)
            : Task.FromResult(OpenedPhoto.None);

    /// <summary>
    /// Opens this one on the person's screen, and says when it can't be. It opens with its marks when it has any, and
    /// whatever goes wrong with those, the photo opens without them.
    /// </summary>
    public Task<OpenedPhoto> TryShowAsync(OfferedPhoto offered, CancellationToken cancellationToken) =>
        _opener.OpenAsync(offered.Id, () => Find(offered.Id) ?? offered, cancellationToken);

    /// <summary>
    /// Puts what a later reading found onto the kept photo with this id, so it opens with those marks from now on. It
    /// gives that photo as it is then, and none once it was let go. A reading that places nobody takes no box away that
    /// the first look put there.
    /// </summary>
    /// <param name="id">What the photo is found by.</param>
    /// <param name="marks">What is drawn on its copy.</param>
    /// <param name="people">How many people that reading saw.</param>
    /// <param name="listed">How many of them it listed.</param>
    public OfferedPhoto? TryMark(Guid id, LabelledMarks marks, PeopleSeen people, int listed)
    {
        lock (_gate)
        {
            var at = _photos.FindIndex(kept => kept.Id == id);
            if (at < 0) return null;

            var marked = (_photos[at] with { Marks = marks, People = people, Listed = listed }).KeepFrom(_photos[at]);
            _photos[at] = marked;
            if (LastOffer?.Id == id) LastOffer = marked;
            return marked;
        }
    }

    /// <summary>
    /// Opens this photo's marked copy beside it, when the person opened it before its marks were there and opened no
    /// other since. It says how that went, and nothing when there is nothing to say.
    /// </summary>
    public Task<OpenedPhoto?> FollowAsync(OfferedPhoto marked, CancellationToken stop) =>
        _opener.FollowAsync(marked, stop);
}
