using Nagwag.Devices.Service.Frames.Strip.Jpeg;

namespace Nagwag.Devices.Service.Frames.Strip.Joining;

/// <summary>
/// A strip as a JPEG holds it: each block's values, already rounded with the photo's own rounding tables. Groups go
/// row by row, each with four blocks of brightness and one of each colour, a block's values in the file's order.
/// </summary>
internal sealed record StripBlocks
{
    private const int MostHeight = 256;
    private const int LargestValue = 1023;

    /// <summary>A strip of this size, with its blocks' values, checked to add up.</summary>
    public StripBlocks(int width, int height, short[] values)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNotEqual(width % PhotoHead.GroupSide, 0);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(height, MostHeight);
        (Width, Height, Values) = (width, height, values);

        var groups = width / PhotoHead.GroupSide * GroupRows;
        ArgumentOutOfRangeException.ThrowIfNotEqual(values.Length, groups * PhotoHead.ValuesInAGroup, nameof(values));
        ArgumentOutOfRangeException.ThrowIfNotEqual(
            values.AsSpan().ContainsAnyExceptInRange<short>(-LargestValue, LargestValue), false, nameof(values));
    }

    /// <summary>How wide the strip is, the photo's width.</summary>
    public int Width { get; }

    /// <summary>How many rows of dots the strip adds.</summary>
    public int Height { get; }

    /// <summary>Every block's values.</summary>
    public ReadOnlyMemory<short> Values { get; }

    /// <summary>The rows of groups that hold the strip, the last perhaps only partly seen.</summary>
    public int GroupRows => (Height + PhotoHead.GroupSide - 1) / PhotoHead.GroupSide;
}
