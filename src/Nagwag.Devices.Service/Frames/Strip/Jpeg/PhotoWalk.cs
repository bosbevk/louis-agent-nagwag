namespace Nagwag.Devices.Service.Frames.Strip.Jpeg;

/// <summary>Reads a picture's codes from front to back, to find where they stop, without opening the picture.</summary>
internal static class PhotoWalk
{
    private const int GroupSide = 16;
    private const int ValuesInABlock = 64;
    private const int MostFirstBits = 11;
    private const int MostRestBits = 10;
    private const int LargestFirst = 2047;

    /// <summary>The symbol for sixteen noughts in a row, the one without a value that doesn't end its block.</summary>
    private const int SixteenNoughts = 0xF0;

    /// <summary>How many blocks a group holds of the brightness and of each colour.</summary>
    private static ReadOnlySpan<int> BlocksOfPart => [4, 1, 1];

    /// <summary>Walks every block of the picture to its end mark, hearing a cancelled call once for each row.</summary>
    public static PhotoEnd WalkToTheEnd(ReadOnlySpan<byte> file, PhotoHead head, CancellationToken token)
    {
        var reader = new BitReader(file[head.DataAt..]);
        var last = new int[BlocksOfPart.Length];
        for (var row = 0; row < head.Height / GroupSide; row++)
        {
            token.ThrowIfCancellationRequested();
            for (var group = 0; group < head.Width / GroupSide; group++)
                WalkGroup(ref reader, head, last);
        }

        var (markerAt, unused) = reader.Finish();
        var end = head.DataAt + markerAt;
        if (unused == 0)
            return new PhotoEnd(end, 0, 0, last);

        // A last byte of FF stands in the file with a nought after it.
        var lastAt = file[end - 1] == 0 && file[end - 2] == 0xFF ? end - 2 : end - 1;
        return new PhotoEnd(lastAt, (uint)file[lastAt] >> unused, 8 - unused, last);
    }

    /// <summary>Walks one group's blocks, keeping each part's running first value.</summary>
    private static void WalkGroup(ref BitReader reader, PhotoHead head, int[] last)
    {
        for (var part = 0; part < last.Length; part++)
        {
            var kind = part == 0 ? 0 : 1;
            for (var block = 0; block < BlocksOfPart[part]; block++)
                last[part] = WalkBlock(ref reader, head.Firsts[kind], head.Rests[kind], last[part]);
        }
    }

    /// <summary>Walks one block and gives its first value, which is coded as a step from the one before.</summary>
    private static int WalkBlock(ref BitReader reader, CodeTable firsts, CodeTable rests, int last)
    {
        var size = firsts.Next(ref reader);
        UnknownPhotoException.ThrowUnless(size <= MostFirstBits);
        var value = last + reader.TakeSigned(size);
        UnknownPhotoException.ThrowUnless(value is >= -LargestFirst and <= LargestFirst);
        for (var at = 1; at < ValuesInABlock; at++)
        {
            var symbol = rests.Next(ref reader);
            var bits = symbol & 0x0F;
            if (bits == 0 && symbol != SixteenNoughts)
                break;

            // The high half of the symbol counts the noughts before this value.
            at += symbol >> 4;
            UnknownPhotoException.ThrowUnless(at < ValuesInABlock);
            UnknownPhotoException.ThrowUnless(bits <= MostRestBits);
            reader.Skip(bits);
        }

        return value;
    }

    /// <summary>
    /// Where the coded data stops: the bytes that are full, the bits after them that are used, and the last first
    /// value of the brightness and of each colour.
    /// </summary>
    internal sealed record PhotoEnd(int WholeBytes, uint OpenBits, int OpenCount, IReadOnlyList<int> LastValues);
}
