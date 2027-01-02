using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Photos.Cutting;

/// <summary>
/// The close-up that goes along when a model is asked who is there: a square inside the photo, with enough room round
/// the place to tell a shape from what stands about it.
/// </summary>
internal static class SpotCloseUp
{
    /// <summary>The longest side of what a model gets, in pixels.</summary>
    public const int Side = 448;

    /// <summary>How much longer the square is than the place's longer side.</summary>
    private const double Room = 1.6;

    /// <summary>The shortest a side of the square is on the photo, in pixels, where the photo has as many.</summary>
    private const int Shortest = 320;

    /// <summary>The close-up. It is work for the processor, so a caller runs it off its own thread.</summary>
    /// <exception cref="PictureRefusedException">The photo can't be opened or cut.</exception>
    public static PictureToRead Cut(EyePhoto photo, ViewArea place) =>
        new(CloseUpCutter.Cut(photo, place, Side, FindSquare), Strip: null);

    /// <summary>
    /// The square round this box, moved to lie inside a photo of this size. It is less high or wide than a square only
    /// where the photo itself is.
    /// </summary>
    internal static PictureBox FindSquare(PictureBox box, int width, int height)
    {
        var longer = Math.Max(box.Right - box.Left, box.Bottom - box.Top);
        var side = Math.Max(Shortest, (int)Math.Round(Room * longer));
        var (left, right) = Lay(box.Left + box.Right, side, width);
        var (top, bottom) = Lay(box.Top + box.Bottom, side, height);
        return new PictureBox(left, top, right, bottom);
    }

    /// <summary>Where a side this long starts and ends, round the middle of two edges, given as their sum.</summary>
    private static (int Start, int End) Lay(int edges, int side, int most)
    {
        var length = Math.Min(side, most);
        var start = Math.Clamp((edges - length) / 2, 0, most - length);
        return (start, start + length);
    }
}
