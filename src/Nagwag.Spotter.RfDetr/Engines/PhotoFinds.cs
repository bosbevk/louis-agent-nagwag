using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Numbers;
using Nagwag.Spotter.RfDetr.Things;

namespace Nagwag.Spotter.RfDetr.Engines;

/// <summary>All that the runs on one photo gave, before any two are joined.</summary>
/// <param name="Finds">The people and animals.</param>
/// <param name="Vehicles">The vehicles. One that two places show stands here twice.</param>
/// <param name="Things">The things.</param>
/// <param name="HasOneOutside">Whether somebody had a box outside the view.</param>
/// <param name="Looked">The places looked at.</param>
internal sealed record PhotoFinds(
    IReadOnlyList<RawFind> Finds,
    IReadOnlyList<SpottedBox> Vehicles,
    FoundThings Things,
    bool HasOneOutside,
    IReadOnlyList<LookedPlace> Looked);
