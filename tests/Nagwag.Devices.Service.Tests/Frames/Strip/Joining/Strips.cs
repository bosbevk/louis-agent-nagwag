using Nagwag.Devices.Service.Frames.Strip.Jpeg;
using Nagwag.Devices.Service.Frames.Strip.Joining;

namespace Nagwag.Devices.Service.Tests.Frames.Strip.Joining;

/// <summary>Strips for the tests to join.</summary>
internal static class Strips
{
    /// <summary>A strip of one flat grey, every value nought.</summary>
    public static StripBlocks Plain(int width, int height) => new(width, height, new short[CountFor(width, height)]);

    /// <summary>
    /// A strip of mixed values from a fixed seed: first values over their whole reach, a few others with long runs of
    /// noughts between them, a first block with none left out and a second with only its last.
    /// </summary>
    public static StripBlocks Mixed(int width, int height)
    {
        var random = new Random(61);
        var values = new short[CountFor(width, height)];
        for (var at = 0; at < values.Length; at++)
        {
            if (at % PhotoHead.ValuesInABlock == 0)
                values[at] = (short)random.Next(-1023, 1024);
            else if (random.Next(20) == 0)
                values[at] = (short)random.Next(-40, 41);
        }

        values.AsSpan(1, 63).Fill(-1023);
        values.AsSpan(65, 62).Clear();
        values[127] = 1023;
        return new StripBlocks(width, height, values);
    }

    /// <summary>A strip with every value at its largest, which codes far longer than any real one.</summary>
    public static StripBlocks Dense(int width, int height)
    {
        var values = new short[CountFor(width, height)];
        values.AsSpan().Fill(1023);
        return new StripBlocks(width, height, values);
    }

    /// <summary>How many values a strip of this size has.</summary>
    public static int CountFor(int width, int height) =>
        width / PhotoHead.GroupSide * ((height + PhotoHead.GroupSide - 1) / PhotoHead.GroupSide) *
        PhotoHead.ValuesInAGroup;
}
