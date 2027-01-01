using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.Pieces;

/// <summary>
/// The places of a photo the model looks at: the whole view, and three pieces of its full height, so that somebody
/// small is larger in one of them. Each covers a little of the next, so whoever stands on a seam is whole in one.
/// </summary>
internal static class LookPieces
{
    /// <summary>
    /// How many of the model's pixels across somebody has to be before not finding them says anything: a first guess,
    /// from four people of the repository's night pictures made smaller, of whom one 14 across was missed once.
    /// </summary>
    private const double LeastPixels = 16;

    /// <summary>How much of the view's width one piece covers.</summary>
    private const double PieceWidth = 0.4;

    /// <summary>The whole view first, then the three from left to right.</summary>
    public static IReadOnlyList<ViewArea> All { get; } =
    [
        new ViewArea(0, 0, 1, 1),
        new ViewArea(0, 0, PieceWidth, 1),
        new ViewArea(0.3, 0, PieceWidth, 1),
        new ViewArea(0.6, 0, PieceWidth, 1)
    ];

    /// <summary>The place of this number as an answer tells it, with how small a box a run on it can find.</summary>
    // Only the width counts: every place is as high as the view, so nobody is higher in one than in another.
    public static LookedPlace LookedAt(int place) =>
        new(All[place], LeastPixels / LoadedModel.Side * All[place].Width);
}
