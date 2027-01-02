using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Tracks;

/// <summary>
/// One person or animal the tracker holds, as it stands at one still. One not seen in a still is only not found there,
/// never gone.
/// </summary>
/// <param name="Id">
/// The tracker's own number for it, never used again. It isn't a person's number, and the same number is not sure to be
/// the same person.
/// </param>
/// <param name="Kind">A person or an animal.</param>
/// <param name="Area">Where it was when it was last found.</param>
/// <param name="IsSeen">Whether it was found in this still.</param>
/// <param name="Unseen">How long ago it was last found, by the still's time.</param>
/// <param name="DoubtedAt">
/// The clock's steady time of the still it was last doubted at, as it was given to the tracker, or none. A later time
/// than that of the last still read whole says it was doubted since.
/// </param>
public sealed record LocalTrack(
    long Id,
    SpottedKind Kind,
    ViewArea Area,
    bool IsSeen,
    TimeSpan Unseen,
    long? DoubtedAt)
{
    /// <summary>
    /// Whether it may at some time have been taken for another. No doubt doesn't say nobody was swapped, since two who
    /// change places between stills can't be told by their boxes.
    /// </summary>
    public bool IsDoubted => DoubtedAt is not null;
}
