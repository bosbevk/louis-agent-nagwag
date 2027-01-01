using Nagwag.Pictures.Opening;
using SkiaSharp;

namespace Nagwag.Pictures.Marking;

/// <summary>Draws boxes with their labels on a copy of a photo.</summary>
public static class PictureMarker
{
    /// <summary>
    /// Returns a new JPEG of the same size with each box, its label and the note on it. Nothing is drawn over the
    /// strip at the bottom. A photo is refused as the cutter refuses it.
    /// </summary>
    /// <param name="jpeg">The photo, which stays as it is.</param>
    /// <param name="stripHeight">The height of the strip at its bottom.</param>
    /// <param name="boxes">What to draw, the most important first.</param>
    /// <param name="note">Words for the whole picture, at its lower left; blank for none.</param>
    /// <param name="times">How many times their usual size line and letters have, for a photo shown small.</param>
    public static byte[] Mark(byte[] jpeg, int stripHeight, IReadOnlyList<LabelledBox> boxes, string note,
        float times = 1)
    {
        try
        {
            return MakeCopy(jpeg, stripHeight, boxes, note, times);
        }
        catch (Exception fault) when (OpenedPicture.IsMissingLibrary(fault))
        {
            throw new PictureRefusedException(PictureFault.DrawingLibraryMissing);
        }
    }

    /// <summary>Draws on the photo's pixels above its strip and writes them as a new JPEG.</summary>
    private static byte[] MakeCopy(byte[] jpeg, int stripHeight, IReadOnlyList<LabelledBox> boxes, string note,
        float times)
    {
        using var picture = OpenedPicture.OpenWhole(jpeg, stripHeight);
        var room = new PictureSize(picture.Width, picture.Height - stripHeight);
        if (!boxes.All(marked => marked.Box.Fits(room)))
            throw new PictureRefusedException(PictureFault.BoxOutside);

        using (var canvas = new SKCanvas(picture))
        {
            canvas.ClipRect(SKRect.Create(room.Width, room.Height));
            using var pen = new MarkPen(canvas, picture.Width, times);
            foreach (var marked in boxes) pen.DrawBox(PlateLayout.ToRect(marked));
            foreach (var plate in PlateLayout.Arrange(boxes, note, new SKSizeI(room.Width, room.Height), pen.Measure))
                pen.DrawPlate(plate);
        }

        using var image = SKImage.FromBitmap(picture);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, OpeningLimits.Quality);
        if (data is null) throw new PictureRefusedException(PictureFault.Unreadable);
        return data.ToArray();
    }
}
