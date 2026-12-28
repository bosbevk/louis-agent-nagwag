namespace Nagwag.Devices.Service.Frames.Strip.Jpeg;

/// <summary>
/// What a picture says before its coded data: its size and where the data starts, its code and rounding tables, the
/// brightness's first and the colour's second, and the places a joined copy changes.
/// </summary>
internal sealed record PhotoHead(
    int Width,
    int Height,
    int DataAt,
    IReadOnlyList<CodeTable> Firsts,
    IReadOnlyList<CodeTable> Rests,
    IReadOnlyList<byte[]> Roundings,
    int HeightAt,
    IReadOnlyList<Range> Exif,
    bool HasJfif)
{
    /// <summary>The side of the square that one group of blocks covers.</summary>
    public const int GroupSide = 16;

    /// <summary>The values of one block, the first and the sixty-three others.</summary>
    public const int ValuesInABlock = 64;

    /// <summary>The values of one group: four blocks of brightness and one of each colour.</summary>
    public const int ValuesInAGroup = 6 * ValuesInABlock;

    /// <summary>How many blocks a group holds of the brightness and of each colour.</summary>
    public static ReadOnlySpan<int> BlocksOfPart => [4, 1, 1];

    /// <summary>Which of the two sets of tables a part uses, the brightness's or the colour's.</summary>
    public static int KindFor(int part) => part == 0 ? 0 : 1;
}
