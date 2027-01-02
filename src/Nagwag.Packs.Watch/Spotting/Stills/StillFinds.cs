using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Tracks;

namespace Nagwag.Packs.Watch.Spotting.Stills;

/// <summary>What was found on one still of the visit. It holds no photo.</summary>
/// <param name="Answer">The spotter's answer, which may be that it couldn't look.</param>
/// <param name="Tracks">What the tracker made of it; none for a still with no time of its own.</param>
internal sealed record StillFinds(SpotterAnswer Answer, TrackedStill? Tracks)
{
    /// <summary>When the spotter was at it, and for how long; none when it never began.</summary>
    public LookTime? Time { get; init; }

    /// <summary>Whether nobody waited for this look as it ended, so only the row of photos had it done.</summary>
    public bool IsOnlyTheRows { get; init; }

    /// <summary>Whether the spotter looked. When it didn't, no box says nothing of who is there.</summary>
    public bool HasLooked => Answer is Spotted;

    /// <summary>The boxes on it.</summary>
    public IReadOnlyList<SpottedBox> Boxes => Answer is Spotted spotted ? spotted.Boxes : [];

    /// <summary>The animals on it that are part of the view, and so are in none of the boxes.</summary>
    public IReadOnlyList<SpottedBox> PartOfView => Answer is Spotted spotted ? spotted.PartOfView : [];

    /// <summary>The tracker's number for whoever is in this box; none when it isn't followed.</summary>
    public long? FindTrack(SpottedBox box) =>
        Tracks?.Tracks.FirstOrDefault(track => track.IsSeen && track.Kind == box.Kind && track.Area == box.Area)?.Id;
}
