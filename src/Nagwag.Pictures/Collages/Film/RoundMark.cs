using SkiaSharp;

namespace Nagwag.Pictures.Collages.Film;

/// <summary>The letter of louis-agent's round mark, as its outline, so it is sharp at every size.</summary>
internal static class RoundMark
{
    /// <summary>The side of the picture the outline was measured on.</summary>
    private const float Side = 1080;

    /// <summary>The corners and bends of the letter, measured on the mark of that size.</summary>
    private const string Outline = "M451.5 253H564V708Q564 742 598 742H628V828H558Q451 828 451 720Z";

    /// <summary>The letter for a mark that fills this square. The caller owns the path.</summary>
    public static SKPath LetterIn(SKRectI place)
    {
        var letter = SKPath.ParseSvgPathData(Outline);
        var (across, down) = (place.Width / Side, place.Height / Side);
        letter.Transform(SKMatrix.CreateScaleTranslation(across, down, place.Left, place.Top));
        return letter;
    }
}
