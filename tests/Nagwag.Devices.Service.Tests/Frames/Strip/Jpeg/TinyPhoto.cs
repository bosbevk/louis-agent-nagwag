using System.Buffers.Binary;
using System.Numerics;

namespace Nagwag.Devices.Service.Tests.Frames.Strip.Jpeg;

/// <summary>
/// Writes a small JPEG by hand, so a test can put one thing past a limit and keep everything else right. Every
/// symbol of its tables has a code of eight bits, which is its place in the table.
/// </summary>
internal static class TinyPhoto
{
    private static readonly byte[] FirstSymbols = [0, 1, 11, 12];
    private static readonly byte[] RestSymbols = [0x00, 0x0A, 0x0B, 0xF0, 0xF1];

    /// <summary>
    /// The picture's bytes. The steps are the first values of its first blocks, each counted from the one before of
    /// its colour; the rest is the codes after the first block's first value. Extra segments stand before its own.
    /// </summary>
    public static byte[] Write(
        int width = 16, int height = 16, int[]? steps = null, byte[]? rest = null, params byte[][] extra)
    {
        var file = new List<byte> { 0xFF, 0xD8 };
        foreach (var segment in extra)
            file.AddRange(segment);

        file.AddRange(Segment(0xDB, [0, .. Enumerable.Repeat((byte)3, 64), 1, .. Enumerable.Repeat((byte)5, 64)]));
        file.AddRange(Segment(0xC0,
        [
            8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 3, 1, 0x22, 0, 2, 0x11, 1, 3, 0x11,
            1,
        ]));
        foreach (byte id in new byte[] { 0, 1 })
        {
            file.AddRange(Table(id, FirstSymbols));
            file.AddRange(Table((byte)(0x10 | id), RestSymbols));
        }

        file.AddRange(Segment(0xDA, [3, 1, 0, 2, 0x11, 3, 0x11, 0, 63, 0]));
        file.AddRange(Data(width / 16 * (height / 16) * 6, steps ?? [], rest ?? [0]));
        file.AddRange([0xFF, 0xD9]);
        return [.. file];
    }

    /// <summary>One segment: its marker, its length and its body.</summary>
    public static byte[] Segment(byte marker, byte[] body)
    {
        var segment = new byte[body.Length + 4];
        segment[0] = 0xFF;
        segment[1] = marker;
        BinaryPrimitives.WriteUInt16BigEndian(segment.AsSpan(2), (ushort)(body.Length + 2));
        body.CopyTo(segment, 4);
        return segment;
    }

    /// <summary>A segment with one code table whose symbols all have codes of eight bits.</summary>
    private static byte[] Table(byte kind, byte[] symbols)
    {
        var counts = new byte[16];
        counts[7] = (byte)symbols.Length;
        return Segment(0xC4, [kind, .. counts, .. symbols]);
    }

    /// <summary>The coded blocks, filled up with ones, with a nought after each full byte.</summary>
    private static List<byte> Data(int blocks, int[] steps, byte[] rest)
    {
        var bits = new List<bool>();
        for (var block = 0; block < blocks; block++)
        {
            var step = block < steps.Length ? steps[block] : 0;
            var size = 32 - BitOperations.LeadingZeroCount((uint)Math.Abs(step));
            Put(bits, Array.IndexOf(FirstSymbols, (byte)size), 8);
            Put(bits, step < 0 ? step + (1 << size) - 1 : step, size);
            foreach (var symbol in block == 0 ? rest : [0])
            {
                Put(bits, Array.IndexOf(RestSymbols, symbol), 8);
                Put(bits, (1 << (symbol & 15)) - 1, symbol & 15);
            }
        }

        while (bits.Count % 8 != 0)
            bits.Add(true);

        var data = new List<byte>();
        for (var at = 0; at < bits.Count; at += 8)
        {
            var one = (byte)Enumerable.Range(0, 8).Sum(bit => bits[at + bit] ? 128 >> bit : 0);
            data.Add(one);
            if (one == 0xFF)
                data.Add(0);
        }

        return data;
    }

    /// <summary>Adds the low bits of a value, the highest first.</summary>
    private static void Put(List<bool> bits, int value, int count)
    {
        for (var bit = count - 1; bit >= 0; bit--)
            bits.Add((value >> bit & 1) == 1);
    }
}
