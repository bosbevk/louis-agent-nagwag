using SkiaSharp;

namespace Nagwag.Pictures.Collages.Film;

/// <summary>Draws a film strip in louis-agent's own colours.</summary>
internal sealed class FilmPen(SKCanvas canvas) : IDisposable
{
    private const int FirstHole = 8;
    private const int HoleEvery = 26;
    private const int HoleWidth = 14;
    private const int HoleHeight = 10;
    private const int HoleDown = 4;
    private const int HoleCorner = 2;

    private const int NumberAt = 2;
    private const int TimeAt = 22;
    private const int Baseline = 18;

    /// <summary>It takes the nearest smaller copy of a photo, which is sharper than a mix of two.</summary>
    private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear, SKMipmapMode.Nearest);

    private readonly SKPaint _night = new() { Color = new SKColor(0x11, 0x0a, 0x3d) };
    private readonly SKPaint _purple = new() { Color = new SKColor(0x6c, 0x4c, 0xff), IsAntialias = true };
    private readonly SKPaint _green = new() { Color = new SKColor(0x7f, 0xe3, 0xb0), IsAntialias = true };
    private readonly SKPaint _white = new() { Color = SKColors.White, IsAntialias = true };
    private readonly SKFont _letters = new(SKTypeface.Default, FilmSizes.Letters);

    /// <summary>A stretch of night blue film with its holes along both edges.</summary>
    public void DrawFilm(SKRectI film)
    {
        canvas.DrawRect(film, _night);
        for (var x = film.Left + FirstHole; x < film.Right - FirstHole; x += HoleEvery)
        {
            DrawHole(x, film.Top + HoleDown);
            DrawHole(x, film.Bottom - FilmSizes.Edge + HoleDown);
        }
    }

    /// <summary>The round mark on the film before the first photo.</summary>
    public void DrawMark(SKRectI film)
    {
        var place = SKRectI.Create((FilmSizes.Lead - FilmSizes.Mark) / 2, film.MidY - (FilmSizes.Mark / 2),
            FilmSizes.Mark, FilmSizes.Mark);
        canvas.DrawOval(place, _purple);
        using var letter = RoundMark.LetterIn(place);
        canvas.DrawPath(letter, _white);
    }

    /// <summary>The whole photo in this place.</summary>
    public void DrawPhoto(SKBitmap photo, SKRectI place)
    {
        using var image = SKImage.FromBitmap(photo);
        canvas.DrawImage(image, place, Sampling);
    }

    /// <summary>A photo's number in green and its time in white. What is too long is cut off at its edge.</summary>
    public void DrawStamp(SKRectI stamp, string number, string time)
    {
        canvas.Save();
        canvas.ClipRect(stamp);
        var numberAt = stamp.Left + NumberAt;
        // A number of two digits or more pushes the time along.
        var timeAt = Math.Max(stamp.Left + TimeAt, numberAt + _letters.MeasureText(number) + FilmSizes.Gap);
        canvas.DrawText(number, numberAt, stamp.Top + Baseline, SKTextAlign.Left, _letters, _green);
        canvas.DrawText(time, timeAt, stamp.Top + Baseline, SKTextAlign.Left, _letters, _white);
        canvas.Restore();
    }

    /// <summary>Lets go of all it draws with.</summary>
    public void Dispose()
    {
        _night.Dispose();
        _purple.Dispose();
        _green.Dispose();
        _white.Dispose();
        _letters.Dispose();
    }

    /// <summary>One hole, its left top corner here.</summary>
    private void DrawHole(int x, int y) =>
        canvas.DrawRoundRect(SKRect.Create(x, y, HoleWidth, HoleHeight), HoleCorner, HoleCorner, _purple);
}
