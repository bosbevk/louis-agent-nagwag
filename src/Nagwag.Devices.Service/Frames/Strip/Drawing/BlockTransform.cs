using Nagwag.Devices.Service.Frames.Strip.Joining;
using Nagwag.Devices.Service.Frames.Strip.Jpeg;

namespace Nagwag.Devices.Service.Frames.Strip.Drawing;

/// <summary>
/// Turns the strip's dots into the blocks a JPEG holds: brightness and two colours at half size, each block's waves
/// rounded with the photo's own rounding tables.
/// </summary>
internal static class BlockTransform
{
    private const int Side = 8;
    private const int Largest = 1023;

    /// <summary>The order a block's values stand in a file: each is its place in the block, row by row.</summary>
    private static ReadOnlySpan<byte> FileOrder =>
    [
        0, 1, 8, 16, 9, 2, 3, 10, 17, 24, 32, 25, 18, 11, 4, 5, 12, 19, 26, 33, 40, 48, 41, 34, 27, 20, 13, 6, 7, 14,
        21, 28, 35, 42, 49, 56, 57, 50, 43, 36, 29, 22, 15, 23, 30, 37, 44, 51, 58, 59, 52, 45, 38, 31, 39, 46, 53,
        60, 61, 54, 47, 55, 62, 63
    ];

    /// <summary>How much each place along a side counts for each wave.</summary>
    private static readonly float[] Waves = MakeWaves();

    /// <summary>The strip's blocks, group by group, hearing a cancelled call once for each row of groups.</summary>
    public static StripBlocks ToBlocks(StripCanvas canvas, IReadOnlyList<byte[]> roundings, CancellationToken token)
    {
        var across = canvas.Width / PhotoHead.GroupSide;
        var down = (canvas.Height + PhotoHead.GroupSide - 1) / PhotoHead.GroupSide;
        var values = new short[across * down * PhotoHead.ValuesInAGroup];
        for (var group = 0; group < across * down; group++)
        {
            if (group % across == 0)
                token.ThrowIfCancellationRequested();

            var into = values.AsSpan(group * PhotoHead.ValuesInAGroup, PhotoHead.ValuesInAGroup);
            var (left, top) = (group % across * PhotoHead.GroupSide, group / across * PhotoHead.GroupSide);
            WriteGroup(canvas, left, top, roundings, into);
        }

        return new StripBlocks(canvas.Width, canvas.Height, values);
    }

    /// <summary>One group's six blocks: four of brightness, then one of each colour.</summary>
    private static void WriteGroup(
        StripCanvas canvas, int left, int top, IReadOnlyList<byte[]> roundings, Span<short> into)
    {
        Span<float> brightness = stackalloc float[Side * Side];
        Span<float> blue = stackalloc float[Side * Side];
        Span<float> red = stackalloc float[Side * Side];
        blue.Clear();
        red.Clear();
        for (var block = 0; block < 4; block++)
        {
            for (var at = 0; at < brightness.Length; at++)
            {
                var (x, y) = (block % 2 * Side + at % Side, block / 2 * Side + at / Side);
                var dot = canvas.ColourAt(left + x, top + y);
                brightness[at] = 0.299f * dot.Red + 0.587f * dot.Green + 0.114f * dot.Blue - 128;

                // The colours are at half size, so each of their dots is the mean of four.
                var half = y / 2 * Side + x / 2;
                blue[half] += (-0.168736f * dot.Red - 0.331264f * dot.Green + 0.5f * dot.Blue) / 4;
                red[half] += (0.5f * dot.Red - 0.418688f * dot.Green - 0.081312f * dot.Blue) / 4;
            }

            WriteBlock(brightness, roundings[0], into.Slice(block * PhotoHead.ValuesInABlock));
        }

        WriteBlock(blue, roundings[1], into.Slice(4 * PhotoHead.ValuesInABlock));
        WriteBlock(red, roundings[1], into.Slice(5 * PhotoHead.ValuesInABlock));
    }

    /// <summary>One block as its waves, each rounded and in the file's order.</summary>
    private static void WriteBlock(ReadOnlySpan<float> dots, byte[] rounding, Span<short> into)
    {
        // Along the rows first and then down the columns gives the same as both at once, in far less work.
        Span<float> rows = stackalloc float[Side * Side];
        for (var at = 0; at < rows.Length; at++)
        {
            var sum = 0f;
            for (var x = 0; x < Side; x++)
                sum += dots[at / Side * Side + x] * Waves[at % Side * Side + x];

            rows[at] = sum;
        }

        for (var at = 0; at < PhotoHead.ValuesInABlock; at++)
        {
            var place = FileOrder[at];
            var sum = 0f;
            for (var y = 0; y < Side; y++)
                sum += rows[y * Side + place % Side] * Waves[place / Side * Side + y];

            var value = (int)MathF.Round(sum / rounding[at], MidpointRounding.AwayFromZero);
            into[at] = (short)Math.Clamp(value, -Largest, Largest);
        }
    }

    /// <summary>The cosines of the eight waves, scaled as a JPEG counts them.</summary>
    private static float[] MakeWaves()
    {
        var waves = new float[Side * Side];
        for (var at = 0; at < waves.Length; at++)
        {
            var (wave, place) = (at / Side, at % Side);
            var scale = wave == 0 ? MathF.Sqrt(0.125f) : 0.5f;
            waves[at] = scale * MathF.Cos((2 * place + 1) * wave * MathF.PI / 16);
        }

        return waves;
    }
}
