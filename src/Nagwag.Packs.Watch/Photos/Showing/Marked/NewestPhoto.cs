using Nagwag.Packs.Watch.Marks;

namespace Nagwag.Packs.Watch.Photos.Showing.Marked;

/// <summary>
/// The newest photo the Eye took in this chat, for the person or for the watch, also when it shows nobody. It is the
/// one "show it" means.
/// </summary>
public sealed class NewestPhoto
{
    private readonly Lock _gate = new();
    private (OfferedPhoto Photo, DateTimeOffset At)? _last;

    /// <summary>
    /// Gives the marks of a photo that no reading has marked yet; none where nothing else finds any. Any thread may
    /// ask.
    /// </summary>
    public Func<EyePhoto, LabelledMarks?>? FindMarks { get; set; }

    /// <summary>The photo and when it was taken, or came where the Eye didn't say; none before the first.</summary>
    public (OfferedPhoto Photo, DateTimeOffset At)? Last
    {
        get
        {
            (OfferedPhoto Photo, DateTimeOffset At)? last;
            lock (_gate) last = _last;
            return last is { Photo: { Marks: null } photo } found
                ? (photo with { Marks = FindMarks?.Invoke(photo.Photo) }, found.At)
                : last;
        }
    }

    /// <summary>This photo was taken, or opened. An older one never takes the place of a newer one.</summary>
    public void Note(OfferedPhoto photo)
    {
        lock (_gate)
        {
            if (_last is { } last && (ReferenceEquals(last.Photo.Photo, photo.Photo) ||
                                      last.Photo.Photo.CaptureSequence > photo.Photo.CaptureSequence)) return;

            _last = (photo, photo.Photo.TakenAt ?? TimeProvider.System.GetUtcNow());
        }
    }

    /// <summary>A reading of this photo found where things are, so it opens with those marks.</summary>
    public void Mark(EyePhoto photo, LabelledMarks marks)
    {
        lock (_gate)
        {
            if (_last is { } last && ReferenceEquals(last.Photo.Photo, photo))
                _last = (last.Photo with { Marks = marks }, last.At);
        }
    }
}
