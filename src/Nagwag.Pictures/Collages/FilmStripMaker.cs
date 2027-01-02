using System.Globalization;
using Nagwag.Pictures.Collages.Drawing;
using Nagwag.Pictures.Collages.Film;
using Nagwag.Pictures.Opening;
using SkiaSharp;

namespace Nagwag.Pictures.Collages;

/// <summary>Makes a film strip of the last few photos of a visit: whole photos, the oldest first.</summary>
public static class FilmStripMaker
{
    /// <summary>
    /// The strip of these photos, each in its own shape under its number and time. One that can't be read is left out
    /// and named, and the strip is shorter.
    /// </summary>
    /// <param name="photos">Six photos at most, in any order. Where somebody is on them is not used.</param>
    /// <exception cref="PictureRefusedException">
    /// No photo can be read, or the drawing library can't be used.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">There are more than six photos.</exception>
    public static Collage Make(IReadOnlyList<CollagePhoto> photos) => OpenedPhotos.Draw(photos, fewest: 1, Draw);

    /// <summary>Draws the film, then every photo with its stamp.</summary>
    private static Collage Draw(OpenedPhotos opened)
    {
        var grid = FilmGrid.For(
            [.. opened.Photos.Select(one => new PictureSize(one.Picture.Width, one.Picture.Height))]);
        using var sheet = new SKBitmap(grid.Size.Width, grid.Size.Height);
        using (var canvas = new SKCanvas(sheet))
        using (var pen = new FilmPen(canvas))
        {
            canvas.Clear(SKColors.White);
            for (var row = 0; row < grid.Rows; row++)
                pen.DrawFilm(grid.Film(row));
            pen.DrawMark(grid.Film(row: 0));
            for (var index = 0; index < opened.Photos.Count; index++)
            {
                var (photo, picture) = opened.Photos[index];
                pen.DrawPhoto(picture, grid.Photo(index));
                pen.DrawStamp(grid.Stamp(index), photo.Number.ToString(CultureInfo.InvariantCulture), photo.Time);
            }
        }

        return Collage.Of(sheet, [.. opened.Photos.Select(one => one.Photo.Number)], opened.LeftOut) with
        {
            Columns = grid.Columns
        };
    }
}
