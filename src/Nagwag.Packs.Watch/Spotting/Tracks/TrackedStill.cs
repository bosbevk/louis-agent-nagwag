using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Spotting.Tracks;

/// <summary>What the tracker makes of one still. No track seen never means that nobody is there.</summary>
/// <param name="Tracks">Every track it holds, seen in this still or not, the oldest first.</param>
/// <param name="OutOfSight">
/// The numbers of the tracks that ended with this still: a look that would have shown them no longer did, or nobody
/// looked there for too long. That says they are out of sight, not gone.
/// </param>
/// <param name="WholeViewCoveredWithin">
/// For anybody at least <see cref="TrackLimits.CloseWidth"/> of the view wide, wherever they stand, some look no older
/// than this would likely have found them there: this still's or an earlier one of the visit. Zero when this still's
/// own look would have. None when this still was not followed or its look didn't go over the whole view, when a box
/// has no track or something faint asks for a look, and while some part has had no close look in the last
/// <see cref="TrackLimits.LongestUnseen"/>. It says nothing of who came to a part after its look.
/// </param>
/// <param name="CallsForALook">Whether the spotter saw something too faint for a box.</param>
/// <param name="Care">
/// How much of the photo the look was asked to go through, or none when nothing was made of it.
/// </param>
/// <param name="Looked">The places the look went through, none when nothing was made of it.</param>
/// <param name="Failed">Why the spotter couldn't look, or none when it did.</param>
/// <param name="IsOutOfTurn">
/// Whether the still was no later than one already followed, so nothing was made of it.
/// </param>
public sealed record TrackedStill(
    IReadOnlyList<LocalTrack> Tracks,
    IReadOnlyList<long> OutOfSight,
    TimeSpan? WholeViewCoveredWithin,
    bool CallsForALook,
    SpotterCare? Care,
    IReadOnlyList<LookedPlace> Looked,
    SpotterFailure? Failed,
    bool IsOutOfTurn)
{
    /// <summary>
    /// Whether the tracks stand for all this still could show: its own look covered the view, every box has a track and
    /// nothing faint asks for a look. It doesn't say that everybody in the photo is known.
    /// </summary>
    public bool IsCertain => WholeViewCoveredWithin == TimeSpan.Zero;
}
