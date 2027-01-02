using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Spotter.RfDetr.Things;

/// <summary>A thing in one row of one run's outputs, before what two runs found twice is made one.</summary>
/// <param name="Thing">What it is, its place in the whole view and its score.</param>
/// <param name="Run">Which place of the photo the run looked at.</param>
/// <param name="IsCut">Whether it touches an edge where that place cuts the photo.</param>
internal sealed record RawThing(SpottedThing Thing, int Run, bool IsCut);
