using System.Buffers.Binary;
using Nagwag.Devices.Service.Frames.Strip.Joining;
using Nagwag.Devices.Service.Frames.Strip.Jpeg;

namespace Nagwag.Devices.Service.Frames.Strip.Warming;

/// <summary>
/// Makes a picture no camera took, of the kind and the size the camera gives and about as heavy, so drawing a strip
/// under it is as much work as under a real one. It shows only noise.
/// </summary>
internal static class MadeUpPhoto
{
    /// <summary>How many values each block has beside its first, about as many as a photo of a yard.</summary>
    private const int ValuesInEachBlock = 9;

    /// <summary>Which tables a segment holds: the values' own in the high half, the number in the low.</summary>
    private const int FirstsTable = 0x00;

    /// <summary>The same for the tables of all the other values.</summary>
    private const int RestsTable = 0x10;

    /// <summary>How many codes the first values have of each length, as the JPEG standard's own example.</summary>
    private static ReadOnlySpan<byte> FirstsCounts => [0, 1, 5, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0];

    /// <summary>The same for all the other values.</summary>
    private static ReadOnlySpan<byte> RestsCounts => [0, 2, 1, 3, 3, 2, 4, 3, 5, 5, 4, 4, 0, 0, 1, 125];

    /// <summary>The picture of this size, both sides a whole number of groups.</summary>
    public static byte[] Make(int width, int height)
    {
        byte[] firsts = [.. Enumerable.Range(0, 12).Select(size => (byte)size)];
        var rests = ListRests();
        var writer = new BitWriter(width * height);
        WriteHead(writer, width, height, firsts, rests);

        var noise = new Random(1);
        var groups = width / PhotoHead.GroupSide * (height / PhotoHead.GroupSide);
        var (firstTable, restTable) = (new CodeTable(FirstsCounts, firsts), new CodeTable(RestsCounts, rests));
        for (var group = 0; group < groups; group++)
        {
            // Each step is taken back by the next of the same part, the brightness's in its own group and the colours'
            // in the one after it, so no value ever runs away.
            for (var block = 0; block < 6; block++)
                WriteBlock(writer, firstTable, restTable, (group + block) % 2 == 0, noise);
        }

        return writer.End();
    }

    /// <summary>
    /// Every symbol the values beside the first can have, the likeliest first, so they get the shortest codes.
    /// </summary>
    private static byte[] ListRests()
    {
        var values = from run in Enumerable.Range(0, 16)
                     from size in Enumerable.Range(1, 10)
                     orderby run + 2 * size, run
                     select (byte)(run << 4 | size);
        return [CodeTable.EndOfBlock, .. values, CodeTable.SixteenNoughts];
    }

    /// <summary>Writes everything before the coded data.</summary>
    private static void WriteHead(BitWriter writer, int width, int height, byte[] firsts, byte[] rests)
    {
        writer.Copy([0xFF, 0xD8]);
        for (byte table = 0; table < 2; table++)
        {
            byte[] roundings = [table, .. Enumerable.Repeat((byte)8, PhotoHead.ValuesInABlock)];
            WriteSegment(writer, 0xDB, roundings);
            WriteSegment(writer, 0xC4, [(byte)(FirstsTable | table), .. FirstsCounts, .. firsts]);
            WriteSegment(writer, 0xC4, [(byte)(RestsTable | table), .. RestsCounts, .. rests]);
        }

        WriteSegment(writer, 0xC0,
        [
            8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 3, 1, 0x22, 0, 2, 0x11, 1, 3, 0x11, 1
        ]);
        WriteSegment(writer, 0xDA, [3, 1, 0x00, 2, 0x11, 3, 0x11, 0, 63, 0]);
    }

    /// <summary>Writes one segment: its mark, its length and what it says.</summary>
    private static void WriteSegment(BitWriter writer, byte marker, ReadOnlySpan<byte> body)
    {
        Span<byte> start = [0xFF, marker, 0, 0];
        BinaryPrimitives.WriteUInt16BigEndian(start[2..], (ushort)(body.Length + 2));
        writer.Copy(start);
        writer.Copy(body);
    }

    /// <summary>Writes one block of noise, its first value a step up or the same step down.</summary>
    private static void WriteBlock(BitWriter writer, CodeTable firsts, CodeTable rests, bool isUp, Random noise)
    {
        // A step of three bits: 101 is five up, and 010 five down.
        WriteValue(writer, firsts, 3, isUp ? 5u : 2u);
        for (var value = 0; value < ValuesInEachBlock; value++)
        {
            var (run, size) = (noise.Next(4), noise.Next(1, 6));
            WriteValue(writer, rests, run << 4 | size, (uint)noise.Next(1 << size));
        }

        var (end, length) = rests.CodeOf(CodeTable.EndOfBlock);
        writer.Put(end, length);
    }

    /// <summary>Writes a symbol, whose low half says how many bits follow it, and then those bits.</summary>
    private static void WriteValue(BitWriter writer, CodeTable table, int symbol, uint bits)
    {
        var (code, length) = table.CodeOf(symbol);
        writer.Put(code, length);
        writer.Put(bits, symbol & 0x0F);
    }
}
