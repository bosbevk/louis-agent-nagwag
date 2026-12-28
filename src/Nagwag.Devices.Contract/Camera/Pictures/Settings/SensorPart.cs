using Nagwag.Devices.Contract.Camera.Pictures.Reported;

namespace Nagwag.Devices.Contract.Camera.Pictures.Settings;

/// <summary>A part of the view in the Eye's own sensor pixels, which can be fitted to a picture's shape.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
internal sealed record SensorPart(int Left, int Top, PixelSize Pixels)
{
    /// <summary>The Eye's sensor in its own pixels, the Camera Module 3's by its maker.</summary>
    private static readonly PixelSize Sensor = new(4608, 2592);

    /// <summary>The pixels nearest this part of the view.</summary>
    public static SensorPart PartOf(ViewArea area)
    {
        var pixels = new PixelSize(ToPixels(area.Width * Sensor.Width), ToPixels(area.Height * Sensor.Height));
        return new SensorPart(ToPixels(area.Left * Sensor.Width), ToPixels(area.Top * Sensor.Height), pixels);
    }

    /// <summary>The smallest part in this shape that shows all of this one, or none when it has no room.</summary>
    public SensorPart? FindGrownTo(PixelSize shape)
    {
        double width = Math.Max(Pixels.Width, (double)Pixels.Height * shape.Width / shape.Height);
        double height = Math.Max(Pixels.Height, (double)Pixels.Width * shape.Height / shape.Width);
        var grown = new PixelSize(ToPixels(width), ToPixels(height));

        return grown.Width <= Sensor.Width && grown.Height <= Sensor.Height ? Resize(grown) : null;
    }

    /// <summary>The largest part in this shape that the view holds, about the same middle.</summary>
    public SensorPart GrowToTheView(PixelSize shape)
    {
        double width = Math.Min(Sensor.Width, (double)Sensor.Height * shape.Width / shape.Height);
        double height = Math.Min(Sensor.Height, (double)Sensor.Width * shape.Height / shape.Width);
        return Resize(new PixelSize(ToPixels(width), ToPixels(height)));
    }

    /// <summary>This many pixels about the same middle, moved in where they would reach outside the view.</summary>
    public SensorPart Resize(PixelSize pixels) =>
        new(Math.Clamp(Left - (pixels.Width - Pixels.Width) / 2, 0, Sensor.Width - pixels.Width),
            Math.Clamp(Top - (pixels.Height - Pixels.Height) / 2, 0, Sensor.Height - pixels.Height), pixels);

    /// <summary>This part as shares of the whole view.</summary>
    public ViewArea ToArea() =>
        new((double)Left / Sensor.Width, (double)Top / Sensor.Height,
            (double)Pixels.Width / Sensor.Width, (double)Pixels.Height / Sensor.Height);

    /// <summary>The nearest whole number of pixels.</summary>
    private static int ToPixels(double pixels) => (int)Math.Round(pixels);
}
