using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Spotter.RfDetr.Pieces;

/// <summary>
/// The places of a photo the model looks at: the whole view, and five pieces, each a third of its width and its full
/// height and half a piece further on than the last, so that somebody small is larger in one of them.
/// </summary>
internal static class LookPieces
{
    /// <summary>The whole view first, then the five from left to right.</summary>
    public static IReadOnlyList<ViewArea> All { get; } =
    [
        new ViewArea(0, 0, 1, 1),
        .. Enumerable.Range(0, 5).Select(step => new ViewArea(step / 6.0, 0, 1 / 3.0, 1))
    ];
}
