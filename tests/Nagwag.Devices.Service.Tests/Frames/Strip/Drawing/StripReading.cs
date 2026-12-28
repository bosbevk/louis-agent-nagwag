using Nagwag.Devices.Service.Frames.Strip.Jpeg;
using Nagwag.Devices.Service.Tests.Frames.Strip.Joining;

namespace Nagwag.Devices.Service.Tests.Frames.Strip.Drawing;

/// <summary>Reads how bright each block of a joined strip is, without opening the picture.</summary>
internal static class StripReading
{
    /// <summary>Each block of the strip's brightness: its place in the strip and its mean, from 0 to 255.</summary>
    public static IReadOnlyList<Block> BlocksOf(byte[] photo, byte[] joined, int width, int photoRows)
    {
        var rounding = PhotoHeadReader.Read(photo).Roundings[0][0];
        var values = BlockReading.ValuesIn(joined);
        var perRow = width / PhotoHead.GroupSide;
        var first = perRow * (photoRows / PhotoHead.GroupSide);
        var blocks = new List<Block>();
        for (var group = first; group < values.Length / PhotoHead.ValuesInAGroup; group++)
        {
            for (var block = 0; block < 4; block++)
            {
                var x = group % perRow * PhotoHead.GroupSide + block % 2 * 8;
                var y = (group - first) / perRow * PhotoHead.GroupSide + block / 2 * 8;
                var value = values[group * PhotoHead.ValuesInAGroup + block * PhotoHead.ValuesInABlock];
                blocks.Add(new Block(x, y, value * rounding / 8.0 + 128));
            }
        }

        return blocks;
    }

    /// <summary>One block of 8 by 8 dots.</summary>
    internal sealed record Block(int X, int Y, double Brightness);
}
