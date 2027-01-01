using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Spotter.RfDetr.Numbers;

/// <summary>What one run of the model gave.</summary>
/// <param name="Finds">The people and animals it found in the view.</param>
/// <param name="HasOneOutside">
/// Whether it also found one whose box lies wholly outside the view, so with no place we can tell.
/// </param>
/// <param name="Vehicles">The vehicles it found in the view, apart, since they call for no look.</param>
internal sealed record FoundInRun(
    IReadOnlyList<RawFind> Finds, bool HasOneOutside, IReadOnlyList<SpottedBox> Vehicles);
