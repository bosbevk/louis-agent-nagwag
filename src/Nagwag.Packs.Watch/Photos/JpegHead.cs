using System.Buffers.Binary;

namespace Nagwag.Packs.Watch.Photos;

/// <summary>What a JPEG says of itself before its pixels start.</summary>
internal static class JpegHead
{
    private const byte Marker = 0xFF;
    private const byte Start = 0xD8;
    private const byte End = 0xD9;
    private const byte Pixels = 0xDA;

    /// <summary>How many rows this JPEG says it has, or none when it doesn't say it in a way we can read.</summary>
    public static int? FindHeight(ReadOnlySpan<byte> jpeg)
    {
        if (jpeg is not [Marker, Start, .. var rest]) return null;

        // Each round goes on by at least one byte, so bytes that lead nowhere come to an end.
        while (rest is [Marker, var kind, ..])
        {
            rest = rest[1..];
            if (kind is Marker) continue;
            if (kind is Pixels or End || rest.Length < 3) return null;

            // Each part tells its own length, the two bytes that tell it included.
            rest = rest[1..];
            int length = BinaryPrimitives.ReadUInt16BigEndian(rest);
            if (length < 2 || length > rest.Length) return null;

            // The part that opens the picture, in the three kinds in use: its length, its depth, then its height.
            if (kind is 0xC0 or 0xC1 or 0xC2)
                return length < 7 ? null : BinaryPrimitives.ReadUInt16BigEndian(rest[3..]);

            rest = rest[length..];
        }

        return null;
    }
}
