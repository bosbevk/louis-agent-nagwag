using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Answers;

/// <summary>
/// The spotter looked, and these are its boxes. No box means none was found, never that nobody is there.
/// </summary>
/// <param name="Number">The number of the photo it looked at.</param>
/// <param name="TakenAt">When that photo was taken, or none.</param>
/// <param name="Boxes">What it found and is sure enough of to draw a box round.</param>
/// <param name="CallsForALook">
/// Whether it saw something too faint for a box that is worth a closer look. It says no place, kind or score of it, so
/// nobody can take it for a box.
/// </param>
/// <param name="Care">How much of the photo it went through.</param>
public sealed record Spotted(
    long Number,
    DateTimeOffset? TakenAt,
    IReadOnlyList<SpottedBox> Boxes,
    bool CallsForALook,
    SpotterCare Care)
    : SpotterAnswer(Number, TakenAt);
