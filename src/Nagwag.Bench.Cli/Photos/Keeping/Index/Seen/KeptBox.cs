using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;

/// <summary>A place in a photo, in shares of it from 0 to 1, to two decimals.</summary>
internal sealed record KeptBox(double Left, double Top, double Width, double Height)
{
    /// <summary>What is kept of this place.</summary>
    public static KeptBox Of(ViewArea area) =>
        new(Math.Round(area.Left, 2), Math.Round(area.Top, 2), Math.Round(area.Width, 2), Math.Round(area.Height, 2));

    /// <summary>The place again; none when the numbers in the file are of no place inside a photo.</summary>
    public ViewArea? ToArea()
    {
        // Rounded, a box at the edge may reach a little past it.
        var (width, height) = (Math.Min(Width, 1 - Left), Math.Min(Height, 1 - Top));
        return Left >= 0 && Top >= 0 && width >= ViewArea.ShortestSide && height >= ViewArea.ShortestSide
            ? new ViewArea(Left, Top, width, height)
            : null;
    }
}
