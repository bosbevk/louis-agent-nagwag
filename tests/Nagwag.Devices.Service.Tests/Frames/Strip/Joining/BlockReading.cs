using System.Buffers.Binary;
using Nagwag.Devices.Service.Frames.Strip.Jpeg;

namespace Nagwag.Devices.Service.Tests.Frames.Strip.Joining;

/// <summary>Reads every block's values of a whole JPEG, so two pictures can be compared block by block.</summary>
internal static class BlockReading
{
    /// <summary>The height the picture gives for itself.</summary>
    public static int HeightIn(byte[] file) => BinaryPrimitives.ReadUInt16BigEndian(file.AsSpan(SizeAt(file)));

    /// <summary>
    /// Every value, group by group as they stand in the file, each block's first in full, in as many rows of groups
    /// as the picture's height needs.
    /// </summary>
    public static short[] ValuesIn(byte[] file)
    {
        // The head is read from a copy one group high, since a joined picture needn't be a size the camera writes.
        var whole = (byte[])file.Clone();
        var rows = (HeightIn(file) + PhotoHead.GroupSide - 1) / PhotoHead.GroupSide;
        BinaryPrimitives.WriteUInt16BigEndian(whole.AsSpan(SizeAt(whole)), PhotoHead.GroupSide);
        var head = PhotoHeadReader.Read(whole);

        var values = new short[head.Width / PhotoHead.GroupSide * rows * PhotoHead.ValuesInAGroup];
        var reader = new BitReader(whole.AsSpan(head.DataAt));
        var last = new int[3];
        var at = 0;
        while (at < values.Length)
        {
            for (var part = 0; part < last.Length; part++)
            {
                for (var block = 0; block < PhotoHead.BlocksOfPart[part]; block++)
                {
                    var into = values.AsSpan(at, PhotoHead.ValuesInABlock);
                    ReadBlock(ref reader, head, PhotoHead.KindFor(part), into, ref last[part]);
                    at += PhotoHead.ValuesInABlock;
                }
            }
        }

        reader.Finish();
        return values;
    }

    /// <summary>Where the picture gives its height: in the last size mark, past any preview's in the Exif.</summary>
    private static int SizeAt(byte[] file) => file.AsSpan().LastIndexOf([(byte)0xFF, (byte)0xC0]) + 5;

    /// <summary>Reads one block into its place.</summary>
    private static void ReadBlock(ref BitReader reader, PhotoHead head, int kind, Span<short> into, ref int last)
    {
        last += reader.TakeSigned(head.Firsts[kind].Next(ref reader));
        into[0] = (short)last;
        for (var at = 1; at < into.Length; at++)
        {
            var symbol = head.Rests[kind].Next(ref reader);
            if (symbol == 0)
                return;

            at += symbol >> 4;
            into[at] = (short)reader.TakeSigned(symbol & 0x0F);
        }
    }
}
