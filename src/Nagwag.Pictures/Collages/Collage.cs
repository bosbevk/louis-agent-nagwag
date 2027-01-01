using Nagwag.Pictures.Opening;
using SkiaSharp;

namespace Nagwag.Pictures.Collages;

/// <summary>Several photos of one visit as one picture, and what became of each.</summary>
/// <param name="Jpeg">The picture.</param>
/// <param name="Size">Its width and height.</param>
/// <param name="Whole">The numbers of the photos shown whole, oldest first.</param>
/// <param name="LeftOut">The numbers of the photos that couldn't be read and are not in it, oldest first.</param>
public sealed record Collage(byte[] Jpeg, PictureSize Size, IReadOnlyList<long> Whole, IReadOnlyList<long> LeftOut)
{
    /// <summary>How many photos stand side by side on a film strip; none for another collage.</summary>
    public int? Columns { get; init; }

    /// <summary>What was drawn on this sheet, as a JPEG.</summary>
    internal static Collage Of(SKBitmap sheet, IReadOnlyList<long> whole, IReadOnlyList<long> leftOut)
    {
        using var image = SKImage.FromBitmap(sheet);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, OpeningLimits.Quality);
        if (data is null) throw new PictureRefusedException(PictureFault.Unreadable);

        return new Collage(data.ToArray(), new PictureSize(sheet.Width, sheet.Height), whole, leftOut);
    }
}
