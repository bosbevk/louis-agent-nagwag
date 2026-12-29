using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Answers;

/// <summary>
/// The spotter looked, and these are its boxes. No box means none was found, never that nobody is there.
/// </summary>
public sealed record Spotted(long Number, DateTimeOffset? TakenAt, IReadOnlyList<SpottedBox> Boxes)
    : SpotterAnswer(Number, TakenAt);
