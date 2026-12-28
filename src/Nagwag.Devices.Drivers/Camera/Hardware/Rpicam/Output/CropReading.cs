using System.Globalization;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Arguments;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;

/// <summary>
/// The crop the still utility prints after a picture: the part of the view it shows, and how many of the sensor's own
/// pixels that part has.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
internal sealed record CropReading(ViewArea Shown, PixelSize RealPixels)
{
    /// <summary>How far in from the sensor's own left edge the view starts, in pixels.</summary>
    private const int ViewLeft = 16;

    /// <summary>How far down from the sensor's own top edge the view starts, in pixels.</summary>
    private const int ViewTop = 24;

    /// <summary>What stands around the four numbers: left and top, then width and height.</summary>
    private static readonly char[] Marks = ['(', ',', ' ', ')', '/', 'x'];

    /// <summary>
    /// The crop in this text, such as <c>(3034, 1695)/460x259</c>, or none when it is written in any other way, reaches
    /// outside the view or holds next to nothing.
    /// </summary>
    public static CropReading? ReadFrom(string? printed)
    {
        if (printed?.Split(Marks, StringSplitOptions.RemoveEmptyEntries) is not
            [var leftText, var topText, var widthText, var heightText]) return null;

        if (Number(leftText) is not { } left || Number(topText) is not { } top) return null;
        if (Number(widthText) is not { } width || Number(heightText) is not { } height) return null;

        // Written out again it must be the very same text, so nothing half read or oddly put passes for a crop.
        string rewritten = string.Create(CultureInfo.InvariantCulture, $"({left}, {top})/{width}x{height}");
        if (rewritten != printed) return null;

        if (Share(left - ViewLeft, width, SensorMode.Full.Width) is not var (fromLeft, wide)) return null;
        if (Share(top - ViewTop, height, SensorMode.Full.Height) is not var (fromTop, high)) return null;
        return new CropReading(new ViewArea(fromLeft, fromTop, wide, high), new PixelSize(width, height));
    }

    /// <summary>
    /// Where a side starts and how long it is, as shares of the whole, or none when it isn't inside or is a sliver.
    /// </summary>
    private static (double Start, double Side)? Share(int start, int side, int whole)
    {
        if (start < 0 || side > whole - start) return null;

        // Neither the sensor's width nor its height has a start and a side whose rounded shares add up to over 1, which
        // no area may.
        double from = (double)start / whole;
        double share = (double)side / whole;
        return share < ViewArea.ShortestSide ? null : (from, share);
    }

    /// <summary>A whole number, or none.</summary>
    private static int? Number(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : null;
}
