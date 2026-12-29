using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Packs.Watch.Marks.Scales;

/// <summary>
/// The numbers in which a model counts places in one picture, from its top left corner and over the whole of it, a
/// strip below the photo with it. Here alone a said place becomes one on the photo.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public abstract record PlaceScale
{
    /// <summary>The most of the photo a place may cover, in percent.</summary>
    private const int MostCovered = 80;

    /// <summary>The number at the photo's right edge.</summary>
    protected abstract double PhotoAcross { get; }

    /// <summary>The number at the photo's lower edge, where a strip begins.</summary>
    protected abstract double PhotoDown { get; }

    /// <summary>The shortest side of a place that is trusted.</summary>
    protected abstract double ShortestPlace { get; }

    /// <summary>The lowest number that still means the left or the top edge.</summary>
    protected abstract double Lowest { get; }

    /// <summary>The highest number that still means the right edge.</summary>
    protected abstract double FurthestAcross { get; }

    /// <summary>The highest number that still means the photo's lower edge.</summary>
    protected abstract double FurthestDown { get; }

    /// <summary>What a model is told of how it counts them.</summary>
    public abstract string TellCounting();

    /// <summary>
    /// The place a model said, in shares of the photo without its strip. An edge a little past the photo's own ends
    /// there. There is no place when a number is missing, an edge is further out, the edges are out of order, or the
    /// place is too small or too large to be trusted.
    /// </summary>
    public ViewArea? FindPlace(int? saidLeft, int? saidTop, int? saidRight, int? saidBottom)
    {
        if (FindEdge(saidLeft, PhotoAcross, FurthestAcross) is not { } left ||
            FindEdge(saidRight, PhotoAcross, FurthestAcross) is not { } right ||
            FindEdge(saidTop, PhotoDown, FurthestDown) is not { } top ||
            FindEdge(saidBottom, PhotoDown, FurthestDown) is not { } bottom)
            return null;

        var across = right - left;
        var down = bottom - top;
        if (across < ShortestPlace || down < ShortestPlace) return null;
        if (100 * across * down > MostCovered * PhotoAcross * PhotoDown) return null;

        var x = left / PhotoAcross;
        var y = top / PhotoDown;
        // A share and what is left beside it may add up to a hair over 1.
        var wide = Math.Min(across / PhotoAcross, 1 - x);
        var high = Math.Min(down / PhotoDown, 1 - y);
        return wide < ViewArea.ShortestSide || high < ViewArea.ShortestSide ? null : new ViewArea(x, y, wide, high);
    }

    /// <summary>This edge on a photo this long, or the photo's own when it is a little past that; none further out.
    /// </summary>
    private double? FindEdge(int? said, double length, double furthest) =>
        said < Lowest || said > furthest ? null : said is { } at ? Math.Clamp(at, 0, length) : null;
}
