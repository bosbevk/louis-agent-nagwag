using SkiaSharp;

namespace Nagwag.Pictures.Marking;

/// <summary>
/// Draws the lines and plates of the marks on one picture, as thick and as large as suits its width. A light edge
/// keeps both in sight on a dark photo, and their purple does on a bright one.
/// </summary>
internal sealed class MarkPen : IDisposable
{
    /// <summary>The width of photo these sizes are for. Another width has them in proportion.</summary>
    private const float SizedFor = 2304;

    private static readonly SKColor Purple = new(0x6b, 0x4d, 0xff);

    private readonly SKCanvas _canvas;
    private readonly float _line;
    private readonly float _edge;
    private readonly float _letters;
    private readonly SKPathEffect _broken;
    private readonly SKPaint _under;
    private readonly SKPaint _over;
    private readonly SKPaint _fill = new() { Color = Purple };
    private readonly SKPaint _ink = new() { Color = SKColors.White, IsAntialias = true };
    private readonly SKFont _font;

    /// <summary>A pen for this canvas, on a picture of this width, drawing this many times as large as usual.</summary>
    public MarkPen(SKCanvas canvas, int width, float times = 1)
    {
        _canvas = canvas;
        var scale = width / SizedFor;
        _line = times * Math.Max(1, 3 * scale);
        _edge = times * Math.Max(1, 2 * scale);
        _letters = times * Math.Max(12, 32 * scale);
        _broken = SKPathEffect.CreateDash([8 * _line, 5 * _line], 0);
        _under = Stroke(SKColors.White, _line + 2 * _edge);
        _over = Stroke(Purple, _line);
        _font = new SKFont(SKTypeface.Default, _letters);
    }

    /// <summary>A broken line round a box, wholly inside it.</summary>
    public void DrawBox(SKRectI box)
    {
        var inset = _line / 2 + _edge;
        var middle = new SKRect(box.Left + inset, box.Top + inset, box.Right - inset, box.Bottom - inset);
        _canvas.DrawRect(middle, _under);
        _canvas.DrawRect(middle, _over);
    }

    /// <summary>
    /// The size of the plate these lines need. A computer with no typeface measures nothing, so the letters are then
    /// counted.
    /// </summary>
    public SKSizeI Measure(IReadOnlyList<string> lines)
    {
        var high = (int)Math.Ceiling(1.4f * _letters);
        return new SKSizeI(Math.Max(high, (int)Math.Ceiling(lines.Max(MeasureAcross) + 0.7f * _letters)),
            high * lines.Count);
    }

    /// <summary>A purple plate with a light edge, and its lines on it in white, never past its sides.</summary>
    public void DrawPlate(Plate plate)
    {
        var spot = plate.Spot;
        _canvas.DrawRect(spot, _fill);
        var rim = SKRect.Create(spot.Left, spot.Top, spot.Width, spot.Height);
        rim.Inflate(-_edge / 2, -_edge / 2);
        using var light = new SKPaint { Color = SKColors.White, Style = SKPaintStyle.Stroke, StrokeWidth = _edge };
        _canvas.DrawRect(rim, light);

        _canvas.Save();
        _canvas.ClipRect(spot);
        var high = (float)spot.Height / plate.Lines.Count;
        foreach (var (at, line) in plate.Lines.Index())
        {
            var baseline = spot.Top + (at + 0.5f) * high + 0.35f * _letters;
            _canvas.DrawText(line, spot.Left + 0.35f * _letters, baseline, SKTextAlign.Left, _font, _ink);
        }

        _canvas.Restore();
    }

    /// <summary>Lets go of all it draws with.</summary>
    public void Dispose()
    {
        _broken.Dispose();
        _under.Dispose();
        _over.Dispose();
        _fill.Dispose();
        _ink.Dispose();
        _font.Dispose();
    }

    /// <summary>How long one line is.</summary>
    private float MeasureAcross(string line)
    {
        var measured = _font.MeasureText(line);
        return measured > 0 ? measured : 0.6f * _letters * line.EnumerateRunes().Count();
    }

    /// <summary>A broken stroke of this colour and width.</summary>
    private SKPaint Stroke(SKColor colour, float width) => new()
    {
        Color = colour,
        Style = SKPaintStyle.Stroke,
        StrokeWidth = width,
        PathEffect = _broken,
        IsAntialias = true
    };
}
