using System.Globalization;

namespace Nagwag.Devices.Service.Frames.Strip.Drawing;

/// <summary>
/// One baked sheet of the strip's letters, read from its greyscale file: how much of each dot every letter covers.
/// </summary>
internal sealed class LetterSheet
{
    /// <summary>The room each cell has at both its sides, for ink that reaches past its letter's own width.</summary>
    public const int Margin = 3;

    private const int MostBytes = 512 * 1024;
    private const int MostWidth = 8192;
    private const int MostRows = 128;

    private static readonly int Letters = Enum.GetValues<StripLetter>().Length;

    private readonly byte[] _file;
    private readonly int _dotsAt;
    private readonly int _width;

    // Where each cell starts, and past the last one where it ends.
    private readonly int[] _starts;

    private LetterSheet(byte[] file, int dotsAt, int width, int height, int[] starts)
    {
        (_file, _dotsAt, _width, Height, _starts) = (file, dotsAt, width, height, starts);
    }

    /// <summary>How many rows a letter's cell has.</summary>
    public int Height { get; }

    /// <summary>Reads a sheet. A file that isn't a whole sheet throws, and so does a missing one.</summary>
    public static LetterSheet ReadFrom(string path)
    {
        using var stream = File.OpenRead(path);
        ThrowUnless(stream.Length <= MostBytes);
        var file = new byte[stream.Length];
        stream.ReadExactly(file);

        // Three lines head it: the kind, the two sides and the largest value.
        var at = 0;
        ThrowUnless(TakeLine(file, ref at).SequenceEqual("P5"u8));
        var sides = System.Text.Encoding.ASCII.GetString(TakeLine(file, ref at)).Split(' ');
        ThrowUnless(TakeLine(file, ref at).SequenceEqual("255"u8));
        ThrowUnless(sides.Length == 2);
        var width = int.Parse(sides[0], NumberStyles.None, CultureInfo.InvariantCulture);
        var rows = int.Parse(sides[1], NumberStyles.None, CultureInfo.InvariantCulture);
        ThrowUnless(width is > 0 and <= MostWidth && rows is > 1 and <= MostRows);
        ThrowUnless(file.Length - at == width * rows);

        // The first row marks where each cell starts.
        var starts = new List<int>();
        for (var x = 0; x < width; x++)
        {
            if (file[at + x] != 0)
                starts.Add(x);
        }

        ThrowUnless(starts.Count == Letters && starts[0] == 0);
        starts.Add(width);
        ThrowUnless(starts.Zip(starts.Skip(1)).All(pair => pair.Second - pair.First >= 2 * Margin));
        return new LetterSheet(file, at + width, width, rows - 1, [.. starts]);
    }

    /// <summary>How far a letter moves the next one on.</summary>
    public int AdvanceOf(StripLetter letter) => WidthOf(letter) - 2 * Margin;

    /// <summary>One row of a letter's cell, with the room at both sides.</summary>
    public ReadOnlySpan<byte> RowOf(StripLetter letter, int row) =>
        _file.AsSpan(_dotsAt + row * _width + _starts[(int)letter], WidthOf(letter));

    /// <summary>How wide a letter's cell is.</summary>
    private int WidthOf(StripLetter letter) => _starts[(int)letter + 1] - _starts[(int)letter];

    /// <summary>The next line of the head, without its end.</summary>
    private static ReadOnlySpan<byte> TakeLine(ReadOnlySpan<byte> file, ref int at)
    {
        var length = file[at..].IndexOf((byte)'\n');
        ThrowUnless(length >= 0);
        var line = file.Slice(at, length);
        at += length + 1;
        return line;
    }

    /// <summary>Refuses the file unless this holds.</summary>
    private static void ThrowUnless(bool holds)
    {
        if (!holds)
            throw new InvalidDataException();
    }
}
