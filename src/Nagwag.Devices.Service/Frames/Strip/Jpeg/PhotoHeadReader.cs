using System.Buffers.Binary;

namespace Nagwag.Devices.Service.Frames.Strip.Jpeg;

/// <summary>
/// Reads what a picture says before its coded data. Only the kind of JPEG the camera writes passes: baseline, one
/// scan, colour at half size, no restart markers, and no larger than the camera's largest.
/// </summary>
internal static class PhotoHeadReader
{
    private const int MostWidth = 4608;
    private const int MostHeight = 2592;
    private const int MostSegments = 64;
    private const int MostSymbols = 256;

    private const byte Marker = 0xFF;
    private const byte StartOfImage = 0xD8;
    private const byte Baseline = 0xC0;
    private const byte Codes = 0xC4;
    private const byte LastFrameKind = 0xCF;
    private const byte Scan = 0xDA;
    private const byte Roundings = 0xDB;
    private const byte RestartInterval = 0xDD;
    private const byte JfifSegment = 0xE0;
    private const byte ExifSegment = 0xE1;

    /// <summary>Brightness at full size, two colours at half.</summary>
    private static ReadOnlySpan<byte> Parts => [1, 0x22, 0, 2, 0x11, 1, 3, 0x11, 1];

    /// <summary>One scan of all three, the brightness on the first tables.</summary>
    private static ReadOnlySpan<byte> WholeScan => [3, 1, 0x00, 2, 0x11, 3, 0x11, 0, 63, 0];

    /// <summary>The picture's head. Segments are stepped over by length, never by looking for an end mark.</summary>
    public static PhotoHead Read(ReadOnlySpan<byte> file)
    {
        UnknownPhotoException.ThrowUnless(file is [Marker, StartOfImage, ..]);
        var firsts = new CodeTable?[2];
        var rests = new CodeTable?[2];
        var roundings = new byte[]?[2];
        var exif = new List<Range>();
        var (width, height, heightAt, hasJfif) = (0, 0, 0, false);
        var at = 2;
        for (var segment = 0; segment < MostSegments; segment++)
        {
            UnknownPhotoException.ThrowUnless(at + 4 <= file.Length && file[at] == Marker);
            var marker = file[at + 1];
            int length = BinaryPrimitives.ReadUInt16BigEndian(file[(at + 2)..]);
            UnknownPhotoException.ThrowUnless(length >= 2);
            UnknownPhotoException.ThrowUnless(at + 2 + length <= file.Length);
            var body = file.Slice(at + 4, length - 2);
            var start = at;
            at += 2 + length;
            switch (marker)
            {
                case Scan:
                    UnknownPhotoException.ThrowUnless(body.SequenceEqual(WholeScan) && width > 0);
                    return new PhotoHead(
                        width, height, at, BothOf(firsts), BothOf(rests), BothOf(roundings), heightAt, exif, hasJfif);
                case Baseline:
                    UnknownPhotoException.ThrowUnless(width == 0);
                    (width, height) = ReadSize(body);

                    // The height stands after the marker, the length and the depth of a value.
                    heightAt = start + 5;
                    break;
                case Codes:
                    ReadCodes(body, firsts, rests);
                    break;
                case Roundings:
                    ReadRoundings(body, roundings);
                    break;
                case RestartInterval:
                    UnknownPhotoException.ThrowUnless(body is [0, 0]);
                    break;
                case > Baseline and <= LastFrameKind:
                    throw new UnknownPhotoException();
                case JfifSegment:
                    hasJfif |= body.StartsWith("JFIF\0"u8);
                    break;
                case ExifSegment:
                    exif.Add(start..at);
                    break;
            }
        }

        throw new UnknownPhotoException();
    }

    /// <summary>The picture's width and height, each a whole number of groups.</summary>
    private static (int Width, int Height) ReadSize(ReadOnlySpan<byte> body)
    {
        UnknownPhotoException.ThrowUnless(body is [8, _, _, _, _, 3, ..] && body[6..].SequenceEqual(Parts));
        int height = BinaryPrimitives.ReadUInt16BigEndian(body[1..]);
        int width = BinaryPrimitives.ReadUInt16BigEndian(body[3..]);
        UnknownPhotoException.ThrowUnless(width is > 0 and <= MostWidth && height is > 0 and <= MostHeight);
        UnknownPhotoException.ThrowUnless(width % PhotoHead.GroupSide == 0 && height % PhotoHead.GroupSide == 0);
        return (width, height);
    }

    /// <summary>Reads the code tables of one segment into their places, a later one over an earlier.</summary>
    private static void ReadCodes(ReadOnlySpan<byte> body, CodeTable?[] firsts, CodeTable?[] rests)
    {
        while (body.Length > 0)
        {
            // The first byte says which table: its kind in the high half and its number in the low, each 0 or 1.
            UnknownPhotoException.ThrowUnless(body.Length >= 17 && (body[0] & 0xEE) == 0);
            var count = 0;
            foreach (var codes in body.Slice(1, 16))
                count += codes;

            UnknownPhotoException.ThrowUnless(count <= MostSymbols);
            UnknownPhotoException.ThrowUnless(17 + count <= body.Length);
            var kind = body[0] >> 4 == 0 ? firsts : rests;
            kind[body[0] & 1] = new CodeTable(body.Slice(1, 16), body.Slice(17, count));
            body = body[(17 + count)..];
        }
    }

    /// <summary>Reads the rounding tables of one segment into their places.</summary>
    private static void ReadRoundings(ReadOnlySpan<byte> body, byte[]?[] roundings)
    {
        while (body.Length > 0)
        {
            // The first byte is the table's number, 0 or 1; anything in its high half would mean longer values.
            UnknownPhotoException.ThrowUnless(body.Length >= 65 && body[0] < 2);
            roundings[body[0]] = body.Slice(1, 64).ToArray();
            body = body[65..];
        }
    }

    /// <summary>A kind's two tables, both of which a whole scan needs.</summary>
    private static T[] BothOf<T>(T?[] tables)
        where T : class =>
        tables is [{ } brightness, { } colour] ? [brightness, colour] : throw new UnknownPhotoException();
}
