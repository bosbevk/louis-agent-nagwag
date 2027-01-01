using Nagwag.Pictures.Opening;
using SkiaSharp;

namespace Nagwag.Pictures.Collages.Film;

/// <summary>Where the rows of a film strip and its photos stand.</summary>
/// <param name="Photos">The size of each photo.</param>
/// <param name="Columns">How many stand side by side.</param>
/// <param name="Height">The height every row has for its photos.</param>
internal sealed record FilmGrid(IReadOnlyList<PictureSize> Photos, int Columns, int Height)
{
    /// <summary>From one photo to the next.</summary>
    private const int Step = FilmSizes.Photo + FilmSizes.Gap;

    public int Rows => (Photos.Count + Columns - 1) / Columns;

    public PictureSize Size => new(FilmSizes.Lead + (Columns * Step), Film(Rows - 1).Bottom);

    private int RowHeight => Height + (2 * FilmSizes.Edge) + FilmSizes.Stamp;

    /// <summary>
    /// The grid for these photos: three across, and two across for four, which leaves no hole. A row is as high as the
    /// highest of them needs, and never higher than a photo may be wide.
    /// </summary>
    public static FilmGrid For(IReadOnlyList<PictureSize> photos)
    {
        var highest = photos.Max(size => (int)Math.Round((double)FilmSizes.Photo * size.Height / size.Width));
        var columns = photos.Count == 4 ? 2 : Math.Min(photos.Count, 3);
        return new FilmGrid(photos, columns, Math.Clamp(highest, 1, FilmSizes.Photo));
    }

    /// <summary>The film of a row, which ends with its last photo.</summary>
    public SKRectI Film(int row)
    {
        var photos = Math.Min(Columns, Photos.Count - (row * Columns));
        return SKRectI.Create(
            0, row * (RowHeight + FilmSizes.BetweenRows), FilmSizes.Lead + (photos * Step), RowHeight);
    }

    /// <summary>The room for a photo's number and time, over it.</summary>
    public SKRectI Stamp(int index) => SKRectI.Create(FilmSizes.Lead + (index % Columns * Step),
        Film(index / Columns).Top + FilmSizes.Edge, FilmSizes.Photo, FilmSizes.Stamp);

    /// <summary>Where a whole photo stands, in its own shape, in the middle of its place.</summary>
    public SKRectI Photo(int index)
    {
        var (size, stamp) = (Photos[index], Stamp(index));
        var scale = Math.Min((double)FilmSizes.Photo / size.Width, (double)Height / size.Height);
        var across = Math.Max(1, (int)Math.Round(size.Width * scale));
        var down = Math.Max(1, (int)Math.Round(size.Height * scale));
        return SKRectI.Create(
            stamp.Left + ((stamp.Width - across) / 2), stamp.Bottom + ((Height - down) / 2), across, down);
    }
}
