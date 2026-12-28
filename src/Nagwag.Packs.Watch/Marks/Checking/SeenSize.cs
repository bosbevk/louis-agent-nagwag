using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Packs.Watch.Marks.Checking;

/// <summary>
/// The size a model really sees of the picture it was sent. The places it gives are in those pixels, counted over the
/// whole picture, a strip below the photo with it.
/// </summary>
/// <param name="Width">Its width in pixels.</param>
/// <param name="Height">Its height in pixels.</param>
/// <param name="PhotoRows">
/// How many of those rows, from the top, are the photo itself; not a whole number when the picture was made smaller.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public sealed record SeenSize(int Width, int Height, double PhotoRows)
{
    /// <summary>The side of the square of pixels that costs a model one picture token.</summary>
    private const int Patch = 28;

    /// <summary>The fewest pixels a side of a place may have.</summary>
    private const int ShortestPlace = 28;

    /// <summary>How many pixels past the photo's own edge a place may say and still mean that edge.</summary>
    private const int FurthestPast = 28;

    /// <summary>The most of the photo a place may cover, in percent.</summary>
    private const int MostCovered = 80;

    /// <summary>What a model with these limits sees of a picture sent to it.</summary>
    /// <param name="width">The width of the picture as sent.</param>
    /// <param name="height">The height of the picture as sent, a strip with it.</param>
    /// <param name="photoRows">The rows of it that are the photo itself; all of them when it has no strip.</param>
    /// <param name="limits">How large a picture the model sees whole.</param>
    public static SeenSize Of(int width, int height, int photoRows, SeenLimits limits)
    {
        var (across, down) = FindSize(width, height, limits);
        return new SeenSize(across, down, (double)photoRows * down / height);
    }

    /// <summary>The picture itself when it fits the limits, and else the largest of its shape that does.</summary>
    private static (int Width, int Height) FindSize(int width, int height, SeenLimits limits)
    {
        if (Fits(width, height, limits)) return (width, height);
        if (height > width)
        {
            var turned = FindSize(height, width, limits);
            return (turned.Height, turned.Width);
        }

        var shape = (double)width / height;
        var fits = 1;
        var tooLong = width;
        while (fits + 1 < tooLong)
        {
            var middle = (fits + tooLong) / 2;
            if (Fits(middle, FindShorter(middle, shape), limits)) fits = middle;
            else tooLong = middle;
        }

        return (fits, FindShorter(fits, shape));
    }

    /// <summary>
    /// The place a model said, in shares of the photo without its strip. An edge a little past the photo's own ends
    /// there. There is no place when a number is missing, an edge is further out, the edges are out of order, or the
    /// place is too small or too large to be trusted.
    /// </summary>
    public ViewArea? FindPlace(SaidPlace said)
    {
        if (FindEdge(said.Left, Width) is not { } left || FindEdge(said.Right, Width) is not { } right ||
            FindEdge(said.Top, PhotoRows) is not { } top || FindEdge(said.Bottom, PhotoRows) is not { } bottom)
            return null;

        var across = right - left;
        var down = bottom - top;
        if (across < ShortestPlace || down < ShortestPlace) return null;
        if (100 * across * down > MostCovered * Width * PhotoRows) return null;

        var x = left / Width;
        var y = top / PhotoRows;
        // A share and what is left beside it may add up to a hair over 1.
        var wide = Math.Min(across / Width, 1 - x);
        var high = Math.Min(down / PhotoRows, 1 - y);
        return wide < ViewArea.ShortestSide || high < ViewArea.ShortestSide ? null : new ViewArea(x, y, wide, high);
    }

    /// <summary>This edge on a photo this long, or the photo's own when it is a little past that; none further out.
    /// </summary>
    private static double? FindEdge(int? said, double length) =>
        said < -FurthestPast || said > length + FurthestPast ? null : said is { } at ? Math.Clamp(at, 0, length) : null;

    /// <summary>Whether a model sees a picture of this size whole.</summary>
    private static bool Fits(int width, int height, SeenLimits limits)
    {
        var across = CountPatches(width);
        var down = CountPatches(height);
        return across * Patch <= limits.LongestSide && down * Patch <= limits.LongestSide &&
            (long)across * down <= limits.MostTokens;
    }

    /// <summary>How many squares it takes to cover this many pixels.</summary>
    private static int CountPatches(int pixels) => (pixels + Patch - 1) / Patch;

    /// <summary>The shorter side beside this longer one, a half going to the even number, as the model's maker does.
    /// </summary>
    private static int FindShorter(int longer, double shape) =>
        Math.Max((int)Math.Round(longer / shape, MidpointRounding.ToEven), 1);
}
