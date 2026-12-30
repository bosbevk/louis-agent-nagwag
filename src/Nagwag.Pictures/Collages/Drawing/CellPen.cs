using SkiaSharp;

namespace Nagwag.Pictures.Collages.Drawing;

/// <summary>Draws the photos and the bars of a collage. Nothing it writes leaves its bar.</summary>
internal sealed class CellPen(SKCanvas canvas) : IDisposable
{
    private const int Edge = 8;

    /// <summary>Where the time starts, past the room for the number.</summary>
    private const int TimeAt = 52;

    private const int Baseline = 34;

    private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    private readonly SKPaint _paper = new() { Color = SKColors.White };
    private readonly SKPaint _ink = new() { Color = SKColors.Black, IsAntialias = true };
    private readonly SKFont _letters = new(SKTypeface.Default, CollageSizes.Letters);
    private readonly SKFont _words = new(SKTypeface.Default, CollageSizes.WordLetters);

    /// <summary>Draws this part of a photo into this place.</summary>
    public void DrawPhoto(SKBitmap photo, SKRect part, SKRect place)
    {
        using var image = SKImage.FromBitmap(photo);
        canvas.DrawImage(image, part, place, Sampling);
    }

    /// <summary>A white bar with the number at its left, the time after it and the word at its right.</summary>
    public void DrawBar(SKRectI bar, string number, string time, string word)
    {
        canvas.DrawRect(bar, _paper);
        var wordAt = bar.Right - Edge - (int)Math.Ceiling(_words.MeasureText(word));
        Write(number, bar, bar.Left + Edge, bar.Left + TimeAt, _letters);
        Write(time, bar, bar.Left + TimeAt, wordAt - Edge, _letters, fit: true);
        Write(word, bar, wordAt, bar.Right, _words);
    }

    /// <summary>Lets go of all it draws with.</summary>
    public void Dispose()
    {
        _paper.Dispose();
        _ink.Dispose();
        _letters.Dispose();
        _words.Dispose();
    }

    /// <summary>Writes in the bar and fits longer timestamps without dropping their last digits.</summary>
    private void Write(string words, SKRectI bar, int from, int to, SKFont font, bool fit = false)
    {
        var width = to - from;
        if (width <= 0) return;

        canvas.Save();
        canvas.ClipRect(new SKRect(from, bar.Top, to, bar.Bottom));
        var needed = fit ? font.MeasureText(words) : 0;
        if (needed > width) canvas.Scale(width / needed, 1, from, bar.Top);
        canvas.DrawText(words, from, bar.Top + Baseline, SKTextAlign.Left, font, _ink);
        canvas.Restore();
    }
}
