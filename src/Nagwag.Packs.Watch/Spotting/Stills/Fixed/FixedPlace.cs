using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Stills.Fixed;

/// <summary>A place where an animal was found, and since when. It stays where the first box was.</summary>
/// <param name="first">The box that was found there first.</param>
/// <param name="foundAt">When the photo of that box was taken.</param>
/// <param name="limits">When what is there is part of the view.</param>
internal sealed class FixedPlace(SpottedBox first, DateTimeOffset foundAt, FixedAnimalLimits limits)
{
    private DateTimeOffset _first = foundAt;
    private DateTimeOffset _last = foundAt;
    private int _photos = 1;

    /// <summary>Whether what is found here was here long enough to be part of the view.</summary>
    public bool IsPartOfView => _photos >= limits.Photos && _last - _first >= limits.StaysFor;

    /// <summary>How much of this place the box covers, when it is of the same animal; else nothing.</summary>
    public double CountShare(SpottedBox box) =>
        box.Animal == first.Animal ? Overlap.CountShare(first.Area, box.Area) : 0;

    /// <summary>Whether this box is at this place.</summary>
    public bool Holds(SpottedBox box) => CountShare(box) >= limits.Overlap;

    /// <summary>Whether nothing was found here for so long before this moment that it is forgotten.</summary>
    public bool IsForgottenAt(DateTimeOffset moment) => (moment - _last).Duration() > limits.ForgottenAfter;

    /// <summary>The animal was found here on a photo of this moment, which may be older than the last one.</summary>
    public void NoteFoundAt(DateTimeOffset moment)
    {
        // A photo may be looked at twice, or after a newer one. Only one that makes the time longer counts.
        if (moment >= _first && moment <= _last) return;

        _photos++;
        if (moment < _first) _first = moment;
        else _last = moment;
    }
}
