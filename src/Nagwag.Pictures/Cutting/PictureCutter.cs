using Nagwag.Pictures.Opening;
using SkiaSharp;

namespace Nagwag.Pictures.Cutting;

/// <summary>Cuts a place from the full-size photo.</summary>
public static class PictureCutter
{
    /// <summary>Returns the requested place in a new JPEG.</summary>
    public static PictureCut Cut(byte[] jpeg, int stripHeight, CutOrder order)
    {
        try
        {
            return MakeCut(jpeg, stripHeight, order);
        }
        catch (Exception fault) when (MissingLibrary(fault))
        {
            throw new PictureRefusedException(PictureFault.DrawingLibraryMissing);
        }
    }

    /// <summary>A native library can fail to load when a drawing type is first used.</summary>
    private static bool MissingLibrary(Exception fault) =>
        fault.GetBaseException() is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException;

    /// <summary>Measure and lift at the original resolution before shrinking the requested place.</summary>
    private static PictureCut MakeCut(byte[] jpeg, int stripHeight, CutOrder order)
    {
        if (order.LongestSide is <= 0 or > OpeningLimits.MaxLongSide)
            throw new PictureRefusedException(PictureFault.TooLarge);
        using var picture = OpenedPicture.Open(jpeg, stripHeight);
        var box = order.Box;
        if (!box.Fits(new PictureSize(picture.Width, picture.Height)))
            throw new PictureRefusedException(PictureFault.BoxOutside);
        if (order.Light is { } light && !box.Contains(light))
            throw new PictureRefusedException(PictureFault.BoxOutside);

        bool brighter = order.Light is { } place && Brightener.Lift(picture, box, place);
        int width = box.Right - box.Left;
        int height = box.Bottom - box.Top;
        double scale = Math.Min(1, (double)order.LongestSide / Math.Max(width, height));
        int across = Math.Max(1, (int)Math.Round(width * scale));
        int down = Math.Max(1, (int)Math.Round(height * scale));
        var source = new SKRect(box.Left, box.Top, box.Right, box.Bottom);
        using var original = SKImage.FromBitmap(picture);
        using var output = new SKBitmap(across, down);
        var sampling = new SKSamplingOptions(SKFilterMode.Linear);
        using (var canvas = new SKCanvas(output))
            canvas.DrawImage(original, source, new SKRect(0, 0, across, down), sampling);

        using var image = SKImage.FromBitmap(output);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, OpeningLimits.Quality);
        if (data is null) throw new PictureRefusedException(PictureFault.Unreadable);
        return new PictureCut(data.ToArray(), new PictureSize(across, down), box, brighter);
    }
}
