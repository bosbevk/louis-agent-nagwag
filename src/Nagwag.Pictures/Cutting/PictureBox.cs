using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Pictures.Opening;

namespace Nagwag.Pictures.Cutting;

/// <summary>Pixels from the left and top up to, but excluding, the right and bottom edges.</summary>
public sealed record PictureBox(int Left, int Top, int Right, int Bottom)
{
    /// <summary>The pixels of a place in a photo, which lie above the strip at its bottom.</summary>
    /// <param name="place">The place, in shares of the photo without its strip.</param>
    /// <param name="picture">The size of the whole picture, its strip with it.</param>
    /// <param name="stripHeight">The height of the strip.</param>
    public static PictureBox Of(ViewArea place, PictureSize picture, int stripHeight)
    {
        var rows = Math.Max(0, picture.Height - stripHeight);
        return new PictureBox(ToPixel(place.Left, picture.Width), ToPixel(place.Top, rows),
            ToPixel(place.Left + place.Width, picture.Width), ToPixel(place.Top + place.Height, rows));
    }

    /// <summary>The edge between two pixels that is nearest to this share of so many.</summary>
    private static int ToPixel(double share, int pixels) =>
        Math.Clamp((int)Math.Round(share * pixels), 0, pixels);

    /// <summary>Whether this box has pixels and lies wholly in the picture.</summary>
    public bool Fits(PictureSize size) =>
        Left >= 0 && Top >= 0 && Right <= size.Width && Bottom <= size.Height &&
        Right > Left && Bottom > Top;

    /// <summary>Whether the whole box to measure lies in this cut.</summary>
    internal bool Contains(PictureBox light) =>
        light.Left >= Left && light.Top >= Top && light.Right <= Right && light.Bottom <= Bottom &&
        light.Right > light.Left && light.Bottom > light.Top;
}
