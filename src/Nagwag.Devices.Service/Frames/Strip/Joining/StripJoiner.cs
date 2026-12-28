using System.Numerics;
using Nagwag.Devices.Service.Frames.Strip.Jpeg;

namespace Nagwag.Devices.Service.Frames.Strip.Joining;

/// <summary>
/// Joins a strip under a finished photo without opening it: the photo's coded bytes are copied, its height raised,
/// and the strip written on in the photo's own codes. The Exif is left out, since its preview would have no strip.
/// </summary>
internal static class StripJoiner
{
    /// <summary>The largest photo a strip is joined to.</summary>
    public const int MostPhotoBytes = 3 * 1024 * 1024;

    /// <summary>The most a strip may add to the photo's file.</summary>
    public const int MostMoreBytes = 128 * 1024;

    /// <summary>The plain mark of a JFIF file, for a photo that has none once its Exif is gone.</summary>
    private static ReadOnlySpan<byte> JfifMark =>
        [0xFF, 0xE0, 0, 16, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0, 1, 1, 0, 0, 1, 0, 1, 0, 0];

    /// <summary>
    /// The photo with the strip under it. A photo that can't be read whole, is too large, lacks a code the strip
    /// needs or leaves too little room gives <see cref="UnknownPhotoException"/>, never a part of a picture.
    /// </summary>
    public static byte[] Join(ReadOnlyMemory<byte> jpeg, StripBlocks strip, CancellationToken token)
    {
        var photo = jpeg.Span;
        UnknownPhotoException.ThrowUnless(photo.Length <= MostPhotoBytes);
        var head = PhotoHeadReader.Read(photo);
        UnknownPhotoException.ThrowUnless(strip.Width == head.Width);

        // The whole photo is walked before a byte is written, so a damaged one is never half joined.
        var end = PhotoWalk.WalkToTheEnd(photo, head, token);
        var writer = new BitWriter(photo.Length + MostMoreBytes);
        WriteHead(writer, photo, head, head.Height + strip.Height);
        writer.Copy(photo[head.DataAt..end.WholeBytes]);
        writer.Put(end.OpenBits, end.OpenCount);
        WriteStrip(writer, head, strip, [.. end.LastValues], token);
        return writer.End();
    }

    /// <summary>Writes everything before the coded data, with the new height and without the Exif.</summary>
    private static void WriteHead(BitWriter writer, ReadOnlySpan<byte> photo, PhotoHead head, int height)
    {
        writer.Copy(photo[..2]);
        if (!head.HasJfif)
            writer.Copy(JfifMark);

        CopyBut(writer, photo, 2..head.HeightAt, head.Exif);
        writer.Copy([(byte)(height >> 8), (byte)height]);
        CopyBut(writer, photo, (head.HeightAt + 2)..head.DataAt, head.Exif);
    }

    /// <summary>Copies a stretch of the photo, leaving out what of these lies in it.</summary>
    private static void CopyBut(BitWriter writer, ReadOnlySpan<byte> photo, Range stretch, IReadOnlyList<Range> left)
    {
        var (from, to) = (stretch.Start.Value, stretch.End.Value);
        foreach (var range in left)
        {
            if (range.Start.Value < from || range.Start.Value >= to)
                continue;

            writer.Copy(photo[from..range.Start]);
            from = range.End.Value;
        }

        writer.Copy(photo[from..to]);
    }

    /// <summary>Writes the strip's blocks on where the photo's stopped, hearing a cancelled call each row.</summary>
    private static void WriteStrip(
        BitWriter writer, PhotoHead head, StripBlocks strip, int[] last, CancellationToken token)
    {
        var values = strip.Values.Span;
        for (var row = 0; row < strip.GroupRows; row++)
        {
            token.ThrowIfCancellationRequested();
            for (var group = 0; group < strip.Width / PhotoHead.GroupSide; group++)
            {
                WriteGroup(writer, head, values[..PhotoHead.ValuesInAGroup], last);
                values = values[PhotoHead.ValuesInAGroup..];
            }
        }
    }

    /// <summary>Writes one group, each block's first value as a step from the one before of its part.</summary>
    private static void WriteGroup(BitWriter writer, PhotoHead head, ReadOnlySpan<short> group, int[] last)
    {
        for (var part = 0; part < last.Length; part++)
        {
            var kind = PhotoHead.KindFor(part);
            for (var block = 0; block < PhotoHead.BlocksOfPart[part]; block++)
            {
                var values = group[..PhotoHead.ValuesInABlock];
                group = group[PhotoHead.ValuesInABlock..];
                WriteValue(writer, head.Firsts[kind], 0, values[0] - last[part]);
                last[part] = values[0];
                WriteRest(writer, head.Rests[kind], values);
            }
        }
    }

    /// <summary>Writes a block's other values, telling each run of noughts with the value after it.</summary>
    private static void WriteRest(BitWriter writer, CodeTable rests, ReadOnlySpan<short> values)
    {
        var noughts = 0;
        for (var at = 1; at < values.Length; at++)
        {
            if (values[at] == 0)
            {
                noughts++;
                continue;
            }

            for (; noughts > 15; noughts -= 16)
                WriteSymbol(writer, rests, CodeTable.SixteenNoughts);

            WriteValue(writer, rests, noughts, values[at]);
            noughts = 0;
        }

        if (noughts > 0)
            WriteSymbol(writer, rests, CodeTable.EndOfBlock);
    }

    /// <summary>Writes a value: its symbol, with the noughts before it and its bits, and then the bits.</summary>
    private static void WriteValue(BitWriter writer, CodeTable table, int noughts, int value)
    {
        var size = 32 - BitOperations.LeadingZeroCount((uint)Math.Abs(value));
        WriteSymbol(writer, table, noughts << 4 | size);

        // A value below nought is written one less, so its first bit is a nought.
        writer.Put((uint)(value < 0 ? value - 1 : value) & ((1u << size) - 1), size);
    }

    /// <summary>Writes a symbol in the table's code for it.</summary>
    private static void WriteSymbol(BitWriter writer, CodeTable table, int symbol)
    {
        var (code, length) = table.CodeOf(symbol);
        writer.Put(code, length);
    }
}
