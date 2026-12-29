using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Changes;

/// <summary>One change worth a line on the screen. It knows no name and no number of anybody.</summary>
/// <param name="What">What changed.</param>
/// <param name="Who">Whether it is about people or animals.</param>
/// <param name="InView">
/// How many of them the photo shows. It is 0 only when the last one went out of the picture, and even then they may
/// still be there.
/// </param>
/// <param name="Place">Where the one is it is about; none when it is about all of them.</param>
/// <param name="From">Where the one that moved was before; none for the other changes.</param>
public sealed record SceneChange(
    SceneChangeKind What, SpottedKind Who, int InView, FirstPlace? Place = null, FirstPlace? From = null);
