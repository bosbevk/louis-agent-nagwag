using Nagwag.Devices.Service.Frames.Strip.Jpeg;

namespace Nagwag.Devices.Service.Frames.Strip.Drawing;

/// <summary>
/// The strip as dots of red, green and blue: the ground, the hairline at its top and the letters, in rows enough to
/// fill the last group of the picture.
/// </summary>
internal sealed class StripCanvas
{
    private static readonly Colour Ground = new(0x14, 0x14, 0x18);
    private static readonly Colour Hairline = new(0x40, 0x40, 0x48);
    private static readonly Colour Dot = new(0x6B, 0x4D, 0xFF);
    private static readonly Colour White = new(0xFF, 0xFF, 0xFF);

    private readonly byte[] _dots;

    private StripCanvas(int width, int height)
    {
        (Width, Height) = (width, height);
        var rows = (height + PhotoHead.GroupSide - 1) / PhotoHead.GroupSide * PhotoHead.GroupSide;
        _dots = new byte[width * rows * 3];
    }

    /// <summary>How wide the strip is.</summary>
    public int Width { get; }

    /// <summary>How many of its rows are seen.</summary>
    public int Height { get; }

    /// <summary>The strip of this width, laid out so.</summary>
    public static StripCanvas Draw(int width, StripLayout layout)
    {
        var canvas = new StripCanvas(width, layout.Height);
        canvas.Fill(0, canvas._dots.Length / 3, Ground);
        canvas.Fill(0, layout.HairlineRows * width, Hairline);
        foreach (var (letter, x) in layout.Letters)
            canvas.Paint(layout.Sheet, letter, x);

        return canvas;
    }

    /// <summary>The colour of one dot.</summary>
    public Colour ColourAt(int x, int y)
    {
        var at = (y * Width + x) * 3;
        return new Colour(_dots[at], _dots[at + 1], _dots[at + 2]);
    }

    /// <summary>Gives a run of dots one colour.</summary>
    private void Fill(int from, int count, Colour colour)
    {
        for (var at = from; at < from + count; at++)
            Set(at, colour);
    }

    /// <summary>Lays a letter over what is there, its cell in the middle of the strip's height.</summary>
    private void Paint(LetterSheet sheet, StripLetter letter, int x)
    {
        var colour = letter == StripLetter.Dot ? Dot : White;
        var top = (Height - sheet.Height) / 2;
        for (var row = Math.Max(0, -top); row < Math.Min(sheet.Height, Height - top); row++)
        {
            var cover = sheet.RowOf(letter, row);
            for (var column = 0; column < cover.Length; column++)
            {
                var across = x - LetterSheet.Margin + column;
                if (cover[column] == 0 || across < 0 || across >= Width)
                    continue;

                var at = (top + row) * Width + across;
                Set(at, ColourAt(across, top + row).MixWith(colour, cover[column]));
            }
        }
    }

    /// <summary>Writes one dot.</summary>
    private void Set(int at, Colour colour) =>
        (_dots[at * 3], _dots[at * 3 + 1], _dots[at * 3 + 2]) = (colour.Red, colour.Green, colour.Blue);

    /// <summary>A colour, each part from 0 to 255.</summary>
    internal readonly record struct Colour(byte Red, byte Green, byte Blue)
    {
        /// <summary>This colour with another laid over it, covering so much of it out of 255.</summary>
        public Colour MixWith(Colour over, int cover) =>
            new(MixPart(Red, over.Red, cover), MixPart(Green, over.Green, cover), MixPart(Blue, over.Blue, cover));

        /// <summary>One part of the two colours, by how much the second covers.</summary>
        private static byte MixPart(int under, int over, int cover) =>
            (byte)((under * (255 - cover) + over * cover + 127) / 255);
    }
}
