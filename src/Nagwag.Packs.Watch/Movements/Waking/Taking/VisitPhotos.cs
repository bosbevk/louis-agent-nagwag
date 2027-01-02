using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Taking;

/// <summary>
/// The photos of the visit that goes on, in this program's memory: those a model read, and those that were skipped
/// since a newer one was there.
/// </summary>
/// <remarks>
/// When they are too many or too large, the oldest skipped one goes first, and then the oldest that was read. One the
/// person was told of stays for as long as it is offered, and those have the same bounds of their own. The last one
/// with somebody in it always stays.
/// </remarks>
/// <param name="most">How many are kept beside those the person was told of.</param>
/// <param name="mostBytes">How large those may be together.</param>
/// <param name="isTold">Whether the person was told of this photo and can still open it.</param>
/// <param name="clock">The time.</param>
internal sealed class VisitPhotos(int most, long mostBytes, Func<EyePhoto, bool> isTold, TimeProvider clock)
{
    /// <summary>Held for each look at them and each change, since photos come while one is read.</summary>
    private readonly Lock _gate = new();

    /// <summary>They, the oldest first.</summary>
    private readonly List<Kept> _photos = [];

    private int _numbers;
    private int _readTo;

    /// <summary>Hears of photos that no model reads any more; left out, nobody does.</summary>
    public Action<IEnumerable<EyePhoto>>? WhenUnread { get; set; }

    /// <summary>How many photos of the visit were let go and never read.</summary>
    public int LetGoUnread { get; private set; }

    /// <summary>
    /// A new visit begins, and nothing of the one before is kept. Gives how many photos of that one were never read.
    /// </summary>
    public int BeginVisit()
    {
        lock (_gate)
        {
            var unread = LetGoUnread + _photos.Count(kept => !kept.IsRead);
            TellUnread(_photos);
            _photos.Clear();
            (_numbers, _readTo, LetGoUnread, LastWithSomebody) = (0, 0, 0, null);
            return unread;
        }
    }

    /// <summary>Keeps this photo as the newest. The same one again changes nothing, and gives false.</summary>
    /// <param name="photo">The photo.</param>
    /// <param name="askedAt">When the camera was asked for it, by this computer's clock.</param>
    public bool Add(EyePhoto photo, DateTimeOffset askedAt)
    {
        lock (_gate)
        {
            if (_photos.Exists(kept => ReferenceEquals(kept.Photo.Photo, photo))) return false;

            var taken = new VisitPhoto(++_numbers, photo.TakenAt ?? clock.GetUtcNow(), photo);
            _photos.Add(new Kept(taken, askedAt, clock.GetTimestamp()));
            LetGo();
            return true;
        }
    }

    /// <summary>
    /// The newest photo, for a model to read; none when that was read already, came longer ago than this, or was asked
    /// for before something moved.
    /// </summary>
    /// <param name="fresh">How long ago it may have come.</param>
    /// <param name="movedAt">When something moved that it has to show; none when nothing did.</param>
    public EyePhoto? TakeNewest(TimeSpan fresh, DateTimeOffset? movedAt)
    {
        lock (_gate)
        {
            if (_photos is not [.., var newest] || newest.Photo.Number <= _readTo) return null;
            if (clock.GetElapsedTime(newest.CameAt) > fresh || newest.AskedAt < movedAt) return null;

            return newest.Photo.Photo;
        }
    }

    /// <summary>
    /// A model reads this photo now. Gives how many before it were skipped, which nobody reads any more.
    /// </summary>
    public int NoteReading(EyePhoto photo)
    {
        lock (_gate)
        {
            var at = FindAt(photo);
            if (at < 0) return 0;

            _photos[at] = _photos[at] with { IsRead = true };
            var skipped = Math.Max(0, _photos[at].Photo.Number - _readTo - 1);
            TellUnread(_photos.Take(at));
            _readTo = Math.Max(_readTo, _photos[at].Photo.Number);
            return skipped;
        }
    }

    /// <summary>This photo was read.</summary>
    /// <param name="photo">The photo.</param>
    /// <param name="marks">Where the reading saw people and things; none when it gave no places.</param>
    /// <param name="hasSomebody">Whether it shows any person.</param>
    public void NoteRead(EyePhoto photo, LabelledMarks? marks, bool hasSomebody)
    {
        lock (_gate)
        {
            var at = FindAt(photo);
            if (at < 0) return;

            _photos[at] = _photos[at] with { Photo = _photos[at].Photo with { Marks = marks } };
            if (hasSomebody) LastWithSomebody = _photos[at].Photo;
        }
    }

    /// <summary>
    /// The last photo of the visit in which a model saw a person, with its own time; none when none did. It stays until
    /// a newer one takes its place, whatever else is let go.
    /// </summary>
    public VisitPhoto? LastWithSomebody { get; private set; }

    /// <summary>The last photos of the visit that are kept, up to this many, the oldest first.</summary>
    public IReadOnlyList<VisitPhoto> ListLast(int count)
    {
        lock (_gate) return [.. _photos.TakeLast(count).Select(kept => kept.Photo)];
    }

    /// <summary>The retained captures before this photo, in time order, with times supplied by the Eye.</summary>
    public IReadOnlyList<VisitPhoto> ListBefore(EyePhoto current, int count)
    {
        lock (_gate)
        {
            var at = FindAt(current);
            if (at < 0 || current.TakenAt is not { } newest) return [];

            var earlier = new List<VisitPhoto>();
            for (var index = at - 1; index >= 0 && earlier.Count < count; index--)
            {
                var one = _photos[index].Photo;
                if (one.Photo.TakenAt is not { } taken || taken >= newest) continue;

                earlier.Add(one);
                newest = taken;
            }

            earlier.Reverse();
            return earlier;
        }
    }

    private int FindAt(EyePhoto photo) => _photos.FindIndex(kept => ReferenceEquals(kept.Photo.Photo, photo));

    /// <summary>Lets go of what is too much, and never of the newest.</summary>
    private void LetGo()
    {
        var untold = _photos.Where(kept =>
            !ReferenceEquals(kept.Photo.Photo, LastWithSomebody?.Photo) && !isTold(kept.Photo.Photo)).ToList();
        var bytes = untold.Sum(kept => (long)kept.Photo.Photo.Jpeg.Length);
        while (untold.Count > 1 && (untold.Count > most || bytes > mostBytes))
        {
            var oldest = untold.SkipLast(1).FirstOrDefault(kept => !kept.IsRead) ?? untold[0];
            untold.Remove(oldest);
            _photos.Remove(oldest);
            bytes -= oldest.Photo.Photo.Jpeg.Length;
            if (oldest.IsRead) continue;

            LetGoUnread++;
            TellUnread([oldest]);
        }
    }

    /// <summary>Nobody reads those of these any more that weren't read by now.</summary>
    private void TellUnread(IEnumerable<Kept> photos) =>
        WhenUnread?.Invoke(photos.Where(kept => !kept.IsRead).Select(kept => kept.Photo.Photo));

    /// <summary>One of them, with when it was asked for and came.</summary>
    private sealed record Kept(VisitPhoto Photo, DateTimeOffset AskedAt, long CameAt, bool IsRead = false);
}
