using Nagwag.Pictures.Opening;
using SkiaSharp;

namespace Nagwag.Pictures.Collages.Drawing;

/// <summary>Where the cells of a collage stand: row by row, each a bar above the square for its photo.</summary>
internal sealed record CollageGrid(int Columns, int Rows)
{
    public PictureSize Size => new(Columns * CollageSizes.CellWidth, Rows * CollageSizes.CellHeight);

    public int Cells => Columns * Rows;

    /// <summary>The grid for so many photos: two across up to four of them, three across for more.</summary>
    public static CollageGrid For(int photos)
    {
        var columns = photos <= 4 ? 2 : 3;
        return new CollageGrid(columns, (photos + columns - 1) / columns);
    }

    /// <summary>The bar of a cell, counted from 0.</summary>
    public SKRectI Bar(int cell) =>
        SKRectI.Create(Left(cell), cell / Columns * CollageSizes.CellHeight, CollageSizes.Photo, CollageSizes.Bar);

    /// <summary>The square a cell has for its photo, under its bar.</summary>
    public SKRectI Square(int cell) =>
        SKRectI.Create(Left(cell), Bar(cell).Bottom, CollageSizes.Photo, CollageSizes.Photo);

    /// <summary>A cell's left edge, half a gap in from where its column starts.</summary>
    private int Left(int cell) => (cell % Columns * CollageSizes.CellWidth) + (CollageSizes.Gap / 2);
}
