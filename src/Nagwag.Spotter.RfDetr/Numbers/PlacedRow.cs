using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Spotter.RfDetr.Numbers;

/// <summary>The box of one row, as four edges in shares of the whole view, which may still reach outside it.</summary>
/// <param name="Left">Its left edge.</param>
/// <param name="Top">Its top edge.</param>
/// <param name="Right">Its right edge.</param>
/// <param name="Bottom">Its bottom edge.</param>
/// <param name="IsCut">Whether it touches an edge where the place the run looked at cuts the photo.</param>
internal readonly record struct PlacedRow(double Left, double Top, double Right, double Bottom, bool IsCut)
{
    /// <summary>A box is four numbers: its middle across and down, its width and its height.</summary>
    public const int Sides = 4;

    /// <summary>The last piece's thirds aren't exact, so a hair short of the photo's side is its side.</summary>
    private const double Hair = 1e-9;

    /// <summary>A row's box, said in shares of this place; none when it has no part in the view.</summary>
    /// <param name="said">The four numbers of the row.</param>
    /// <param name="place">The place the run looked at.</param>
    /// <param name="cutEdge">How near a piece's side an edge counts as cut, as a share of the piece's width.</param>
    public static PlacedRow? Of(ReadOnlySpan<float> said, ViewArea place, double cutEdge)
    {
        double left = said[0] - (said[2] / 2), right = said[0] + (said[2] / 2);
        double top = said[1] - (said[3] / 2), bottom = said[1] + (said[3] / 2);

        // The pieces are as high as the photo, so only their left and right sides can cut it.
        var isCut = (place.Left > 0 && left <= cutEdge) ||
            (place.Left + place.Width < 1 - Hair && right >= 1 - cutEdge);
        var row = new PlacedRow(place.Left + (left * place.Width), place.Top + (top * place.Height),
            place.Left + (right * place.Width), place.Top + (bottom * place.Height), isCut);
        return SpottedBox.ReachesTheView(row.Left, row.Top, row.Right, row.Bottom) ? row : null;
    }

    /// <summary>It as a box of this kind.</summary>
    public SpottedBox ToBox(SpottedKind kind, double score) =>
        SpottedBox.FromEdges(kind, Left, Top, Right, Bottom, score);

    /// <summary>The part of the view it covers.</summary>
    public ViewArea ToArea() => SpottedBox.PlaceOf(Left, Top, Right, Bottom);
}
