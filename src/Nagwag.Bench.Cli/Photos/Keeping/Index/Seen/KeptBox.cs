using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;

/// <summary>A place in a photo, in shares of it from 0 to 1, to two decimals.</summary>
internal sealed record KeptBox(double Left, double Top, double Width, double Height)
{
    /// <summary>What is kept of this place.</summary>
    public static KeptBox Of(ViewArea area) =>
        new(Math.Round(area.Left, 2), Math.Round(area.Top, 2), Math.Round(area.Width, 2), Math.Round(area.Height, 2));
}
