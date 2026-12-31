using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Answers;

/// <summary>
/// The spotter looked, and these are its boxes. No box means none was found, never that nobody is there.
/// </summary>
/// <param name="Number">The number of the photo it looked at.</param>
/// <param name="TakenAt">When that photo was taken, or none.</param>
/// <param name="Boxes">What it found and is sure enough of to draw a box round.</param>
/// <param name="CallsForALook">
/// Whether it saw something worth a closer look that has no box of its own. It says no place, kind or score of it, so
/// nobody can take it for a box.
/// </param>
/// <param name="Care">How much of the photo it was asked to go through.</param>
/// <param name="Looked">The places it went through, each with how small a box it can find there.</param>
public sealed record Spotted(
    long Number,
    DateTimeOffset? TakenAt,
    IReadOnlyList<SpottedBox> Boxes,
    bool CallsForALook,
    SpotterCare Care,
    IReadOnlyList<LookedPlace> Looked)
    : SpotterAnswer(Number, TakenAt)
{
    /// <summary>Whether this look would likely have found somebody who stood here.</summary>
    public bool WouldShow(ViewArea somebody) => Looked.Any(place => place.WouldShow(somebody));
}
