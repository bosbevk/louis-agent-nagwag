using Nagwag.Pictures.Opening;
using SkiaSharp;

namespace Nagwag.Pictures.Pressing;

/// <summary>Makes a photo with nothing on it, for whoever tries the way a photo goes before there is one.</summary>
public static class BlankPicture
{
    /// <summary>An even grey JPEG of this size, with no strip.</summary>
    /// <exception cref="PictureRefusedException">The drawing library isn't there, or can't make this size.</exception>
    public static byte[] Make(int width, int height)
    {
        try
        {
            return Draw(width, height);
        }
        catch (Exception fault) when (OpenedPicture.IsMissingLibrary(fault))
        {
            throw new PictureRefusedException(PictureFault.DrawingLibraryMissing);
        }
    }

    private static byte[] Draw(int width, int height)
    {
        if (width is <= 0 or > OpeningLimits.MaxWidth || height is <= 0 or > OpeningLimits.MaxHeight)
            throw new PictureRefusedException(PictureFault.TooLarge);

        using var picture = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque);
        picture.Erase(SKColors.Gray);
        using var image = SKImage.FromBitmap(picture);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, OpeningLimits.Quality);
        return data?.ToArray() ?? throw new PictureRefusedException(PictureFault.Unreadable);
    }
}
