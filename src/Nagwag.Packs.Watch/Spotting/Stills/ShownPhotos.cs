using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Spotting.Stills;

/// <summary>
/// The last photos of the visit in which the person finder has anything, so a line about a way somebody went can go
/// with the photo that shows them. They are in memory alone.
/// </summary>
internal sealed class ShownPhotos
{
    /// <summary>The most photos that are kept, which is half a minute at two a second.</summary>
    private const int MostKept = 60;

    private readonly Lock _gate = new();
    private readonly List<(EyePhoto Photo, StillFinds Finds)> _photos = [];

    /// <summary>Keeps this photo when anybody or any vehicle is in it, and lets go of the oldest beyond that.</summary>
    public void Take(EyePhoto photo, StillFinds finds)
    {
        if (finds.Answer is not Spotted spotted || spotted.Boxes.Count + (spotted.Vehicles?.Count ?? 0) == 0) return;

        lock (_gate)
        {
            _photos.Add((photo, finds));
            if (_photos.Count > MostKept) _photos.RemoveAt(0);
        }
    }

    /// <summary>A new visit begins.</summary>
    public void Clear()
    {
        lock (_gate) _photos.Clear();
    }

    /// <summary>The photo that was taken then; none when it isn't kept.</summary>
    public (EyePhoto Photo, StillFinds Finds)? Find(DateTimeOffset takenAt)
    {
        lock (_gate)
            return _photos.FindLastIndex(one => one.Photo.TakenAt == takenAt) is >= 0 and var at ? _photos[at] : null;
    }
}
