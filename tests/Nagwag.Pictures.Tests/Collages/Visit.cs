using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Pictures.Collages;
using SkiaSharp;
using Drawn = Nagwag.Pictures.Tests.Cutting.Pictures;

namespace Nagwag.Pictures.Tests.Collages;

/// <summary>Drawn photos of a visit, and where their cells are in a collage of them.</summary>
internal static class Visit
{
    /// <summary>The side of the square a cell has for its photo.</summary>
    public const int Side = 440;

    public static readonly CollageWords Words = new("whole photo", "empty");

    /// <summary>Somebody in the middle of the room: the square round this box is well inside the photo.</summary>
    public static readonly ViewArea InTheMiddle = new(0.45, 0.35, 0.08, 0.3);

    /// <summary>A photo of one colour, of the Eye's size.</summary>
    public static CollagePhoto Photo(long number, SKColor colour, params ViewArea[] boxes) =>
        Photo(number, Drawn.Draw(2304, 1296, canvas => canvas.Clear(colour)), boxes);

    /// <summary>A photo of these bytes, with no strip.</summary>
    public static CollagePhoto Photo(long number, byte[] jpeg, params ViewArea[] boxes) =>
        new(number, "21:04:0" + number, jpeg, StripHeight: 0, boxes);

    /// <summary>The square a cell has for its photo, in a collage this many cells across.</summary>
    public static SKRectI Cell(int index, int columns) =>
        SKRectI.Create((index % columns * 448) + 4, (index / columns * 480) + 40, Side, Side);

    /// <summary>The colour in the middle of a cell's square.</summary>
    public static SKColor Middle(SKBitmap collage, int index, int columns)
    {
        var cell = Cell(index, columns);
        return collage.GetPixel(cell.MidX, cell.MidY);
    }

    /// <summary>How many pixels of this area are so.</summary>
    public static int Count(SKBitmap picture, SKRectI area, Func<SKColor, bool> isSo) =>
        Enumerable.Range(area.Left, area.Width)
            .Sum(x => Enumerable.Range(area.Top, area.Height).Count(y => isSo(picture.GetPixel(x, y))));

    /// <summary>
    /// A red pixel still, even at its cell's edge, where a JPEG blurs it a little. White, black and grey are not.
    /// </summary>
    public static bool IsStillRed(SKColor colour) => colour is { Red: > 150, Green: < 80, Blue: < 80 };

    /// <summary>The same colour, give or take what a JPEG does to it.</summary>
    public static bool IsNear(SKColor colour, SKColor wanted) => Math.Abs(colour.Red - wanted.Red) < 40 &&
        Math.Abs(colour.Green - wanted.Green) < 40 && Math.Abs(colour.Blue - wanted.Blue) < 40;
}
