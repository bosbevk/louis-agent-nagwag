using Nagwag.Devices.Contract.Camera.Pictures.Reported;

namespace Nagwag.Devices.Contract.Camera.Pictures.Settings;

/// <summary>
/// What part of the view one picture shows and how wide it comes. One that asks for neither is the whole view at its
/// usual width.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public sealed record PictureFraming
{
    /// <summary>The Eye's sensor in its own pixels, the Camera Module 3's by its maker.</summary>
    private static readonly PixelSize Sensor = new(4608, 2592);

    /// <summary>All of the view.</summary>
    private static readonly ViewArea WholeView = new(0, 0, 1, 1);

    /// <summary>The part of the whole view to show; none shows all of it.</summary>
    public ViewArea? Area { get; init; }

    /// <summary>
    /// How wide the picture comes, in pixels; none gives the part's real pixels, never above
    /// <see cref="PictureLimits.WidestPicture"/>.
    /// </summary>
    public int? Width { get; init; }

    /// <summary>
    /// What a picture framed like this shows on the Eye's sensor, and how large it comes. Its height follows from the
    /// part's shape, so nothing is ever out of proportion.
    /// </summary>
    public FramingReading WorkOutReading()
    {
        var shown = Area ?? WholeView;
        var real = new PixelSize(ToPixels(shown.Width * Sensor.Width), ToPixels(shown.Height * Sensor.Height));
        int width = Width ?? Math.Min(real.Width, PictureLimits.WidestPicture);
        var size = new PixelSize(width, ToPixels((double)width * real.Height / real.Width));
        return new FramingReading(shown, real, size);
    }

    /// <summary>The nearest whole number of pixels.</summary>
    private static int ToPixels(double pixels) => (int)Math.Round(pixels);
}
