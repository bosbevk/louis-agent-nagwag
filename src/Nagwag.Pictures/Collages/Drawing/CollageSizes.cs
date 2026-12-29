namespace Nagwag.Pictures.Collages.Drawing;

/// <summary>
/// The sizes of a collage, in its own pixels, but for the smallest square, which is in the photo's.
/// </summary>
internal static class CollageSizes
{
    public const int FewestPhotos = 2;
    public const int MostPhotos = 6;

    /// <summary>The side of the square a cell has for its photo.</summary>
    public const int Photo = 440;

    public const int Bar = 40;
    public const int Gap = 8;
    public const int CellWidth = Photo + Gap;
    public const int CellHeight = Bar + Photo;

    /// <summary>The letters of a number and a time, which makes digits about 28 high.</summary>
    public const int Letters = 38;

    public const int WordLetters = 26;
    public const int SmallestSquare = 220;
    public const int LargestEnlargement = 2;

    /// <summary>The room kept on every side of the boxes, as a share of their size.</summary>
    public const double Room = 0.25;

    public const byte Plain = 128;
}
