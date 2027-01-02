using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Spotter.RfDetr.Numbers;

/// <summary>
/// A person or an animal in one row of one run's outputs, before any is joined or left out. Only some become boxes.
/// </summary>
/// <param name="Box">Its kind, its place in the whole view and its score.</param>
/// <param name="Run">The number of the run, so two finds of one run are told apart.</param>
/// <param name="Place">The place of the photo that run looked at.</param>
/// <param name="IsCut">Whether it touches an edge where that place cuts the photo.</param>
/// <param name="LeadsItsRow">Whether nothing else scores higher in its row, as an animal needs for a box.</param>
internal sealed record RawFind(SpottedBox Box, int Run, ViewArea Place, bool IsCut, bool LeadsItsRow);
