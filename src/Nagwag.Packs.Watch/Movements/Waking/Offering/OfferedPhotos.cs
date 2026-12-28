using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Packs.Watch.Movements.Waking.Offering;

/// <summary>
/// The photos the person was offered, for as long as the chat runs: they may sleep, and ask in the morning. They are
/// in this program's memory and nowhere else, and one becomes a file only once the person asks to see it. Its marks are
/// drawn only then, on a copy.
/// </summary>
/// <param name="limits">How many are kept and how large they may be together. The oldest goes first.</param>
/// <param name="screen">Where the person sees one.</param>
/// <param name="draw">What draws the marks on a copy, which a test may break or slow down.</param>
internal sealed class OfferedPhotos(WakeLimits limits, IPhotoScreen screen, Func<OfferedPhoto, byte[]>? draw = null)
{
    /// <summary>The longest the person waits for the marks. After that the photo opens without them.</summary>
    private static readonly TimeSpan LongestDrawing = TimeSpan.FromSeconds(2);

    private readonly Func<OfferedPhoto, byte[]> _draw = draw ?? PhotoMarker.Draw;
    private readonly Lock _gate = new();
    private readonly Queue<OfferedPhoto> _photos = [];
    private long _bytes;
    private Task<byte[]>? _drawing;

    /// <summary>The one offered last, with its marks; none when none was.</summary>
    public OfferedPhoto? LastOffer { get; private set; }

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
    /// can't be offered: no photo opens on this computer, or it is larger than all of them may be together.
    /// </summary>
    public bool TryKeep(OfferedPhoto offered)
    {
        var photo = offered.Photo;
        if (screen.WhyNot() is not null || photo.Jpeg.Length > limits.PhotoBytes) return false;

        lock (_gate)
        {
            _photos.Enqueue(offered);
            LastOffer = offered;
            _bytes += photo.Jpeg.Length;
            while (_photos.Count > limits.PhotosKept || _bytes > limits.PhotoBytes)
                _bytes -= _photos.Dequeue().Photo.Jpeg.Length;
            return true;
        }
    }

    /// <summary>The kept one with this id; none once it was let go.</summary>
    public OfferedPhoto? Find(Guid id)
    {
        lock (_gate) return _photos.FirstOrDefault(kept => kept.Id == id);
    }

    /// <summary>Opens the last one on the person's screen, and says when it can't be.</summary>
    public Task<ShownPhoto> TryShowLastAsync(CancellationToken cancellationToken) =>
        LastOffer is { } offered
            ? TryShowAsync(offered, cancellationToken)
            : Task.FromResult(ShownPhoto.NotShown);

    /// <summary>
    /// Opens this one on the person's screen, and says when it can't be. It opens with its marks when it has any, and
    /// whatever goes wrong with those, the photo opens without them.
    /// </summary>
    public async Task<ShownPhoto> TryShowAsync(OfferedPhoto offered, CancellationToken cancellationToken)
    {
        if (await TryShowMarkedAsync(offered, cancellationToken)) return offered.TellShown(isMarked: true);

        return await screen.ShowAsync(offered.Photo, cancellationToken) is null
            ? offered.TellShown(isMarked: false)
            : ShownPhoto.NotShown;
    }

    /// <summary>Starts a drawing; none while one that took too long still runs, so they never pile up.</summary>
    private Task<byte[]>? TryDraw(OfferedPhoto offered)
    {
        lock (_gate)
        {
            if (_drawing is { IsCompleted: false }) return null;
            return _drawing = Task.Run(() => _draw(offered));
        }
    }

    /// <summary>Opens a copy with the marks, and says no when there is nothing to mark or it can't be.</summary>
    private async Task<bool> TryShowMarkedAsync(OfferedPhoto offered, CancellationToken stop)
    {
        if (offered.Marks is not { All.Count: > 0 } || TryDraw(offered) is not { } drawing) return false;

        try
        {
            var marked = await drawing.WaitAsync(LongestDrawing, stop);
            return await screen.TryShowMarkedAsync(offered.Photo, marked, stop);
        }
        catch (Exception) when (!stop.IsCancellationRequested)
        {
            // Whatever went wrong, the photo itself is still there to open.
            return false;
        }
    }
}
