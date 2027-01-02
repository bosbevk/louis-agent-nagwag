using System.Runtime.CompilerServices;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Keeping.Counting;

/// <summary>
/// Counts the photos that are kept and that no look was given, each once. Any thread may call it.
/// </summary>
internal sealed class UnreadPhotos
{
    private readonly Lock _gate = new();

    /// <summary>The photos by their identity, and whether each counts now. It holds on to none of them.</summary>
    private readonly ConditionalWeakTable<object, StrongBox<bool>> _photos = [];

    private long _count;

    /// <summary>How many there are so far.</summary>
    public long Count => Volatile.Read(ref _count);

    /// <summary>The packet these are in goes to no model. One that a look had already doesn't count.</summary>
    public void Add(IEnumerable<EyePhoto> photos)
    {
        lock (_gate)
        {
            foreach (var photo in photos)
                if (_photos.TryAdd(photo.Identity, new StrongBox<bool>(true))) _count++;
        }
    }

    /// <summary>A look is given this one, or it was never kept, so it doesn't count, now or later.</summary>
    public void LeaveOut(EyePhoto photo)
    {
        lock (_gate)
        {
            var counts = _photos.GetValue(photo.Identity, static _ => new StrongBox<bool>());
            if (counts.Value) _count--;
            counts.Value = false;
        }
    }
}
