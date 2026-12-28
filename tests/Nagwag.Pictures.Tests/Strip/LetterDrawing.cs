using System.Globalization;
using System.Text;
using Nagwag.Testing;
using SkiaSharp;

namespace Nagwag.Pictures.Tests.Strip;

/// <summary>
/// Draws one sheet of the strip's letters: a greyscale picture of cells side by side, each value how much of that dot
/// is covered. The first row marks where each cell begins. A cell is the letter's own width with a little room at both
/// sides, and what is drawn stands in the middle of its height. The order of the cells is the device's StripLetter.
/// </summary>
internal static class LetterDrawing
{
    private const int Margin = 3;
    private const string Fonts = "tests/Nagwag.Pictures.Tests/Strip";

    /// <summary>The whole sheet as the bytes of a PGM file.</summary>
    public static byte[] DrawSheet(int nameSize, int timeSize)
    {
        using var semiBold = SKTypeface.FromFile(RepositoryFolder.PathOf($"{Fonts}/Geist-SemiBold.ttf"));
        using var regular = SKTypeface.FromFile(RepositoryFolder.PathOf($"{Fonts}/Geist-Regular.ttf"));
        using var name = FontOf(semiBold, nameSize);
        using var chip = FontOf(semiBold, timeSize);
        using var time = FontOf(regular, timeSize);
        var height = 2 * nameSize;
        var cells = new List<Cell> { DrawName(name, height), DrawDot(name, height), DrawChip(chip, height) };

        var words = CultureInfo.InvariantCulture.DateTimeFormat.MonthNames.Take(12)
            .Concat("0123456789,: ".Select(letter => letter.ToString()));
        cells.AddRange(words.Select(word => DrawWord(time, word, height)));
        return Join(cells, height);
    }

    /// <summary>A font that draws smooth shapes, the same at every place on the sheet.</summary>
    private static SKFont FontOf(SKTypeface face, int size) =>
        new(face, size) { Edging = SKFontEdging.Antialias, Subpixel = true, Hinting = SKFontHinting.None };

    /// <summary>The row the letters stand on, which puts the middle of a capital in the middle of the cell.</summary>
    private static float BaselineOf(SKFont font, int height) =>
        MathF.Round((height + font.Metrics.CapHeight) / 2, MidpointRounding.AwayFromZero);

    /// <summary>The name with a gap for its dot and the white ring around that gap, its letters drawn closer.</summary>
    private static Cell DrawName(SKFont font, int height)
    {
        var (size, baseline) = (font.Size, BaselineOf(font, height));
        var (ringStart, across) = PlaceDot(font);
        var rest = ringStart + across + 0.05f * size;
        var width = rest + "uis-agent Eye".Sum(letter => AdvanceOf(font, letter));
        return DrawCell(width, height, (canvas, paint) =>
        {
            DrawClosely(canvas, paint, font, "l", 0, baseline);
            DrawClosely(canvas, paint, font, "uis-agent Eye", rest, baseline);

            // The ring is white at nine tenths.
            paint.Color = SKColors.White.WithAlpha(230);
            paint.Style = SKPaintStyle.Stroke;
            paint.StrokeWidth = 0.045f * size;
            var middle = baseline - 0.04f * size - across / 2;
            canvas.DrawCircle(ringStart + across / 2, middle, (across - paint.StrokeWidth) / 2, paint);
        });
    }

    /// <summary>The dot alone, where the name's ring stands, since it is painted in its own colour.</summary>
    private static Cell DrawDot(SKFont font, int height)
    {
        var size = font.Size;
        var (ringStart, across) = PlaceDot(font);
        var middle = BaselineOf(font, height) - 0.04f * size - across / 2;
        return DrawCell(ringStart + across, height, (canvas, paint) =>
            canvas.DrawCircle(ringStart + across / 2, middle, 0.41f * size / 2, paint));
    }

    /// <summary>Where the ring starts after the l, and how wide it is around the dot.</summary>
    private static (float Start, float Across) PlaceDot(SKFont font) =>
        (AdvanceOf(font, 'l') + 0.05f * font.Size, (0.41f + 2 * 0.045f) * font.Size);

    /// <summary>The white outlined chip that says Pretend, with its room after the name.</summary>
    private static Cell DrawChip(SKFont font, int height)
    {
        const string word = "Pretend";
        var size = font.Size;
        var line = MathF.Max(1.5f, 0.11f * size);
        var corner = MathF.Max(5, 0.36f * size);
        var room = 0.7f * size;
        var boxWidth = font.MeasureText(word) + size + 2 * line;
        var boxHeight = 1.35f * size + 2 * line;
        return DrawCell(room + boxWidth, height, (canvas, paint) =>
        {
            canvas.DrawText(word, room + line + size / 2, BaselineOf(font, height), SKTextAlign.Left, font, paint);
            paint.Style = SKPaintStyle.Stroke;
            paint.StrokeWidth = line;
            var top = (height - boxHeight) / 2;
            var box = SKRect.Create(room + line / 2, top + line / 2, boxWidth - line, boxHeight - line);
            canvas.DrawRoundRect(box, corner - line / 2, corner - line / 2, paint);
        });
    }

    /// <summary>A month, a digit or a mark of the time.</summary>
    private static Cell DrawWord(SKFont font, string word, int height) =>
        DrawCell(font.MeasureText(word), height, (canvas, paint) =>
            canvas.DrawText(word, 0, BaselineOf(font, height), SKTextAlign.Left, font, paint));

    /// <summary>How far one letter of the name moves on: 0.035 of the size closer than the font says.</summary>
    private static float AdvanceOf(SKFont font, char letter) =>
        font.MeasureText(letter.ToString()) - 0.035f * font.Size;

    /// <summary>Draws the name's letters one by one, each closer to the next.</summary>
    private static void DrawClosely(SKCanvas canvas, SKPaint paint, SKFont font, string text, float x, float baseline)
    {
        foreach (var letter in text)
        {
            canvas.DrawText(letter.ToString(), x, baseline, SKTextAlign.Left, font, paint);
            x += AdvanceOf(font, letter);
        }
    }

    /// <summary>One cell, drawn from its left edge at nought, its room at both sides added.</summary>
    private static Cell DrawCell(float advance, int height, Action<SKCanvas, SKPaint> draw)
    {
        var width = (int)MathF.Round(advance, MidpointRounding.AwayFromZero) + 2 * Margin;
        using var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Alpha8, SKAlphaType.Premul));
        bitmap.Erase(SKColors.Transparent);
        using var canvas = new SKCanvas(bitmap);
        using var paint = new SKPaint { Color = SKColors.White, IsAntialias = true };
        canvas.Translate(Margin, 0);
        draw(canvas, paint);
        canvas.Flush();
        return new Cell(width, bitmap.Bytes, bitmap.RowBytes);
    }

    /// <summary>The cells side by side under the row that marks them.</summary>
    private static byte[] Join(IReadOnlyList<Cell> cells, int height)
    {
        var width = cells.Sum(cell => cell.Width);
        var header = Encoding.ASCII.GetBytes($"P5\n{width} {height + 1}\n255\n");
        var sheet = new byte[header.Length + width * (height + 1)];
        header.CopyTo(sheet, 0);
        var x = 0;
        foreach (var cell in cells)
        {
            sheet[header.Length + x] = 255;
            for (var row = 0; row < height; row++)
            {
                var into = header.Length + width * (row + 1) + x;
                cell.Dots.AsSpan(row * cell.RowBytes, cell.Width).CopyTo(sheet.AsSpan(into));
            }

            x += cell.Width;
        }

        return sheet;
    }

    /// <summary>One drawn cell: its width and its dots, row by row.</summary>
    private sealed record Cell(int Width, byte[] Dots, int RowBytes);
}
