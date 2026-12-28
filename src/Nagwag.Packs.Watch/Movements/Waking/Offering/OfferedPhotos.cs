using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Packs.Watch.Movements.Waking.Offering;

/// <summary>
/// The photos the person was offered, for as long as the chat runs: they may sleep, and ask in the morning. They are
/// in this program's memory and nowhere else, and one becomes a file only once the person asks to see it.
/// </summary>
/// <param name="limits">How many are kept and how large they may be together. The oldest goes first.</param>
/// <param name="screen">Where the person sees one.</param>
internal sealed class OfferedPhotos(WakeLimits limits, IPhotoScreen screen)
{
    private readonly Lock _gate = new();
    private readonly Queue<EyePhoto> _photos = [];
    private long _bytes;

    /// <summary>The one offered last; none when none was.</summary>
    public EyePhoto? Last { get; private set; }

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
    /// can't be offered: no photo opens on this computer, or it is larger than all of them may be together.
    /// </summary>
    public bool TryKeep(EyePhoto photo)
    {
        if (screen.WhyNot() is not null || photo.Jpeg.Length > limits.PhotoBytes) return false;

        lock (_gate)
        {
            _photos.Enqueue(photo);
            Last = photo;
            _bytes += photo.Jpeg.Length;
            while (_photos.Count > limits.PhotosKept || _bytes > limits.PhotoBytes)
                _bytes -= _photos.Dequeue().Jpeg.Length;
            return true;
        }
    }

    /// <summary>Opens the last one on the person's screen, and says no when it can't be.</summary>
    public async Task<bool> TryShowLastAsync(CancellationToken cancellationToken) =>
        Last is { } photo && await screen.ShowAsync(photo, cancellationToken) is null;
}
