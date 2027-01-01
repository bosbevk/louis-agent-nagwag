using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.Pieces;

/// <summary>
/// The places of a photo the model looks at: the whole view, and its left and right half at full height, so that
/// somebody small is larger in one of them. Both go a little past the middle, so whoever is small there is in both.
/// </summary>
internal static class LookPieces
{
    /// <summary>
    /// How many of the model's pixels across somebody has to be before not finding them says anything: a first guess,
    /// from four people of the repository's night pictures made smaller, of whom one 14 across was missed once.
    /// </summary>
    private const double LeastPixels = 16;

    /// <summary>How much of the view's width one piece covers.</summary>
    private const double PieceWidth = 0.55;

    /// <summary>The whole view first, then the left piece and the right one.</summary>
    public static IReadOnlyList<ViewArea> All { get; } =
    [
        new ViewArea(0, 0, 1, 1),
        new ViewArea(0, 0, PieceWidth, 1),
        new ViewArea(0.45, 0, PieceWidth, 1)
    ];

    /// <summary>The place of this number as an answer tells it, with how small a box a run on it can find.</summary>
    // Only the width counts: every place is as high as the view, so nobody is higher in one than in another.
    public static LookedPlace LookedAt(int place) =>
        new(All[place], LeastPixels / LoadedModel.Side * All[place].Width);
}
