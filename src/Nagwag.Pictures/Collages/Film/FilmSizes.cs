namespace Nagwag.Pictures.Collages.Film;

/// <summary>The sizes of a film strip, in its own pixels.</summary>
internal static class FilmSizes
{
    /// <summary>The longest side a photo is shown at.</summary>
    public const int Photo = 640;

    /// <summary>The film between two photos.</summary>
    public const int Gap = 10;

    /// <summary>The film before the first photo of a row, where the mark stands.</summary>
    public const int Lead = 64;

    /// <summary>The film above and below a row, where the holes are.</summary>
    public const int Edge = 18;

    /// <summary>The room over a photo for its number and time.</summary>
    public const int Stamp = 24;

    /// <summary>The white between two rows.</summary>
    public const int BetweenRows = 6;

    public const int Mark = 50;
    public const int Letters = 17;
}
