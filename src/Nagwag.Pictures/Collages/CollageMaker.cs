using System.Globalization;
using Nagwag.Pictures.Collages.Drawing;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;
using SkiaSharp;
using Opened = (Nagwag.Pictures.Collages.CollagePhoto Photo, SkiaSharp.SKBitmap Picture);

namespace Nagwag.Pictures.Collages;

/// <summary>Makes one picture of the last few photos of a visit, oldest first, row by row.</summary>
public static class CollageMaker
{
    /// <summary>
    /// The collage of these photos. Every cell shows the same square of its photo, with room round whoever is in any
    /// of them. A photo with no box is shown whole, and so are all of them when no one square would do. A photo that
    /// can't be read is left out and named. Nothing is drawn on a photo.
    /// </summary>
    /// <param name="photos">Six photos at most, in any order.</param>
    /// <param name="words">The words for the bars.</param>
    /// <exception cref="PictureRefusedException">
    /// Fewer than two photos can be read, or the drawing library can't be used.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">There are more than six photos.</exception>
    public static Collage Make(IReadOnlyList<CollagePhoto> photos, CollageWords words)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(photos.Count, CollageSizes.MostPhotos, nameof(photos));
        try
        {
            return MakeFrom(photos, words);
        }
        catch (Exception fault) when (OpenedPicture.IsMissingLibrary(fault))
        {
            throw new PictureRefusedException(PictureFault.DrawingLibraryMissing);
        }
    }

    /// <summary>Opens what can be opened, draws it and lets every picture go again.</summary>
    private static Collage MakeFrom(IReadOnlyList<CollagePhoto> photos, CollageWords words)
    {
        var opened = new List<Opened>();
        var leftOut = new List<long>();
        try
        {
            foreach (var photo in photos.OrderBy(photo => photo.Number))
                Open(photo, opened, leftOut);
            if (opened.Count < CollageSizes.FewestPhotos)
                throw new PictureRefusedException(PictureFault.TooFewPhotos);

            return Draw(opened, words, leftOut);
        }
        finally
        {
            foreach (var (_, picture) in opened)
                picture.Dispose();
        }
    }

    /// <summary>Takes a photo in without its strip, or notes that it can't be read.</summary>
    private static void Open(CollagePhoto photo, List<Opened> opened, List<long> leftOut)
    {
        try
        {
            opened.Add((photo, OpenedPicture.Open(photo.Jpeg, photo.StripHeight)));
        }
        catch (PictureRefusedException)
        {
            leftOut.Add(photo.Number);
        }
    }

    /// <summary>
    /// The one square for all of them. There is none when the photos differ in size, when more than half of them have
    /// no box, or when the boxes lie too far apart.
    /// </summary>
    private static PictureBox? FindSquare(IReadOnlyList<Opened> opened)
    {
        var sizes = opened.Select(one => new PictureSize(one.Picture.Width, one.Picture.Height)).Distinct().ToList();
        var boxed = opened.Count(one => one.Photo.Boxes.Count > 0);
        if (sizes.Count > 1 || boxed * 2 < opened.Count)
            return null;

        return CollageWindow.Of(sizes[0], [.. opened.SelectMany(one => one.Photo.Boxes)]);
    }

    /// <summary>Draws every cell and writes the whole as a JPEG.</summary>
    private static Collage Draw(IReadOnlyList<Opened> opened, CollageWords words, IReadOnlyList<long> leftOut)
    {
        var grid = CollageGrid.For(opened.Count);
        var square = FindSquare(opened);
        var whole = new List<long>();
        using var sheet = new SKBitmap(grid.Size.Width, grid.Size.Height);
        using (var canvas = new SKCanvas(sheet))
        using (var pen = new CellPen(canvas))
        {
            canvas.Clear(new SKColor(CollageSizes.Plain, CollageSizes.Plain, CollageSizes.Plain));
            for (var cell = opened.Count; cell < grid.Cells; cell++)
                pen.DrawBar(grid.Bar(cell), "", "", words.Empty);
            for (var cell = 0; cell < opened.Count; cell++)
            {
                var (photo, picture) = opened[cell];
                var cut = photo.Boxes.Count > 0 ? square : null;
                if (cut is null)
                    whole.Add(photo.Number);
                DrawPhoto(pen, picture, cut, grid.Square(cell));
                var number = photo.Number.ToString(CultureInfo.InvariantCulture);
                pen.DrawBar(grid.Bar(cell), number, photo.Time, cut is null ? words.WholePhoto : "");
            }
        }

        using var image = SKImage.FromBitmap(sheet);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, OpeningLimits.Quality);
        if (data is null) throw new PictureRefusedException(PictureFault.Unreadable);
        return new Collage(data.ToArray(), grid.Size, whole, leftOut);
    }

    /// <summary>
    /// The cut of a photo over the whole square, or the whole photo in the middle of it, never more than twice its
    /// size.
    /// </summary>
    private static void DrawPhoto(CellPen pen, SKBitmap picture, PictureBox? cut, SKRectI square)
    {
        if (cut is not null)
        {
            pen.DrawPhoto(picture, new SKRect(cut.Left, cut.Top, cut.Right, cut.Bottom), square);
            return;
        }

        var scale = Math.Min(
            CollageSizes.LargestEnlargement,
            (double)CollageSizes.Photo / Math.Max(picture.Width, picture.Height));
        var across = Math.Max(1, (int)Math.Round(picture.Width * scale));
        var down = Math.Max(1, (int)Math.Round(picture.Height * scale));
        var place = SKRectI.Create(
            square.Left + ((square.Width - across) / 2), square.Top + ((square.Height - down) / 2), across, down);
        pen.DrawPhoto(picture, SKRect.Create(picture.Width, picture.Height), place);
    }
}
