using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;

namespace Nagwag.Pictures.Pressing;

/// <summary>
/// Presses places of a photo into squares of numbers, as a model that looks at a photo takes it. The photo is opened
/// once, however many places are asked for, and its strip is never part of one.
/// </summary>
public static class PicturePresser
{
    /// <summary>
    /// For each place, in the order asked, a square <paramref name="side"/> pixels each way, its shape not kept: red,
    /// green and blue from 0 to 255, not rounded, row by row.
    /// </summary>
    /// <exception cref="PictureRefusedException">The photo, a place or the side can't be used.</exception>
    public static IReadOnlyList<float[]> Press(
        byte[] jpeg, int stripHeight, int side, IReadOnlyList<ViewArea> places)
    {
        try
        {
            return PressOpened(jpeg, stripHeight, side, places);
        }
        catch (Exception fault) when (OpenedPicture.IsMissingLibrary(fault))
        {
            throw new PictureRefusedException(PictureFault.DrawingLibraryMissing);
        }
    }

    /// <summary>Opens the photo without its strip and presses each place of it.</summary>
    private static List<float[]> PressOpened(
        byte[] jpeg, int stripHeight, int side, IReadOnlyList<ViewArea> places)
    {
        if (side is <= 0 or > OpeningLimits.MaxLongSide)
            throw new PictureRefusedException(PictureFault.TooLarge);

        using var picture = OpenedPicture.Open(jpeg, stripHeight);
        var size = new PictureSize(picture.Width, picture.Height);
        var squares = new List<float[]>(places.Count);
        foreach (var place in places)
        {
            // The strip is gone already, so the place is measured in all there is.
            var box = PictureBox.Of(place, size, 0);
            if (!box.Fits(size))
                throw new PictureRefusedException(PictureFault.BoxOutside);

            squares.Add(Bilinear.Press(picture.GetPixelSpan(), picture.RowBytes, box, side));
        }

        return squares;
    }
}
