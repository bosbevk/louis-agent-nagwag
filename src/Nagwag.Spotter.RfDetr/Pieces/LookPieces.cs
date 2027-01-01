using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.Pieces;

/// <summary>
/// The places of a photo the model looks at: the whole view, and pieces of it at full height, so that somebody small
/// is larger in one of them. Each piece covers a part of the next, so whoever is small on a seam is whole in one.
/// </summary>
internal sealed class LookPieces
{
    /// <summary>
    /// How many of the model's pixels across somebody has to be before not finding them says anything: a first guess,
    /// from four people of the repository's night pictures made smaller, of whom one 14 across was missed once.
    /// </summary>
    private const double LeastPixels = 16;

    private LookPieces(double width, params IEnumerable<double> lefts) =>
        All = [new ViewArea(0, 0, 1, 1), .. lefts.Select(left => new ViewArea(left, 0, width, 1))];

    /// <summary>For the processor, which is slow: the left and the right half, a little past the middle each.</summary>
    public static LookPieces ForTheProcessor { get; } = new(0.55, 0, 0.45);

    /// <summary>For the graphics card: five pieces a third of the view wide, each half a piece further on.</summary>
    public static LookPieces ForTheCard { get; } = new(1 / 3.0, Enumerable.Range(0, 5).Select(step => step / 6.0));

    /// <summary>The whole view first, then the pieces from left to right.</summary>
    public IReadOnlyList<ViewArea> All { get; }

    /// <summary>The places as an answer tells them, each with how small a box a run on it can find.</summary>
    // Only the width counts: every place is as high as the view, so nobody is higher in one than in another.
    public IReadOnlyList<LookedPlace> Looked =>
        [.. All.Select(place => new LookedPlace(place, LeastPixels / LoadedModel.Side * place.Width))];
}
