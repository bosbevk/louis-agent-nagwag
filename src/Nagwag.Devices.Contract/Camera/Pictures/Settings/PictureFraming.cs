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
    /// <summary>All of the view.</summary>
    private static readonly ViewArea WholeView = new(0, 0, 1, 1);

    /// <summary>The part of the whole view to show; none shows all of it.</summary>
    public ViewArea? Area { get; init; }

    /// <summary>
    /// How wide the picture comes, in pixels and in whole blocks of <see cref="PictureLimits.BlockSide"/>; none gives
    /// the part's real pixels, or as many of them as fit in <see cref="PictureLimits.WidestPicture"/> and
    /// <see cref="PictureLimits.HighestPicture"/>.
    /// </summary>
    public int? Width { get; init; }

    /// <summary>
    /// What a picture framed like this really shows on the Eye's sensor, and how large it comes. Its size is in whole
    /// blocks, and a little more of the view is shown to fill them, so nothing is stretched.
    /// </summary>
    public FramingReading WorkOutReading()
    {
        var asked = SensorPart.PartOf(Area ?? WholeView);
        return Width is { } width ? FrameAtWidth(asked, width) : FrameInItsOwnPixels(asked);
    }

    /// <summary>How large a picture framed like this comes, whether or not the camera's limits allow it.</summary>
    public PixelSize WorkOutSize() => WorkOutReading().Size!;

    /// <summary>A part at the width named. One with no room to grow in the view loses a little instead.</summary>
    private static FramingReading FrameAtWidth(SensorPart asked, int width)
    {
        double height = (double)width * asked.Pixels.Height / asked.Pixels.Width;
        var holdsAll = new PixelSize(width, RoundUpToBlocks(height));
        if (asked.FindGrownTo(holdsAll) is { } grown) return ReadingOf(grown, holdsAll);

        var nearest = new PixelSize(width, RoundToBlocks(height));
        return ReadingOf(asked.FindGrownTo(nearest) ?? asked.GrowToTheView(nearest), nearest);
    }

    /// <summary>A part as large as its own pixels, or smaller where they are more than a picture may have.</summary>
    private static FramingReading FrameInItsOwnPixels(SensorPart asked)
    {
        var (width, height) = asked.Pixels;
        double scale = Math.Min(1, Math.Min((double)PictureLimits.WidestPicture / width,
            (double)PictureLimits.HighestPicture / height));

        // The most a picture may be is half the sensor each way and in whole blocks, so the view always has room.
        var size = new PixelSize(RoundUpToBlocks(width * scale), RoundUpToBlocks(height * scale));
        var shown = new PixelSize((int)Math.Round(size.Width / scale), (int)Math.Round(size.Height / scale));
        return ReadingOf(asked.Resize(shown), size);
    }

    /// <summary>What a picture of this size says when it shows this part.</summary>
    private static FramingReading ReadingOf(SensorPart shown, PixelSize size) =>
        new(shown.ToArea(), shown.Pixels, size);

    /// <summary>The fewest whole blocks that hold this many pixels.</summary>
    // A side that comes out a hair over a whole number, by the way a computer divides, doesn't get a block for it.
    private static int RoundUpToBlocks(double pixels) =>
        (int)Math.Ceiling(Math.Round(pixels, 6) / PictureLimits.BlockSide) * PictureLimits.BlockSide;

    /// <summary>The whole blocks nearest this many pixels.</summary>
    private static int RoundToBlocks(double pixels) =>
        (int)Math.Round(pixels / PictureLimits.BlockSide) * PictureLimits.BlockSide;
}
