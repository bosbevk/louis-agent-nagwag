namespace Nagwag.Devices.Service.Frames.Strip.Jpeg;

/// <summary>
/// What a picture says before its coded data: its size, where the data starts, and its code tables, the brightness's
/// first and the colour's second. Firsts read each block's first value, rests the other sixty-three.
/// </summary>
internal sealed record PhotoHead(
    int Width, int Height, int DataAt, IReadOnlyList<CodeTable> Firsts, IReadOnlyList<CodeTable> Rests);
