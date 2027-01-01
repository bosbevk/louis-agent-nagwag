namespace Nagwag.Packs.Watch.Marks;

/// <summary>The marks of one photo, people first, and how many were left out.</summary>
/// <param name="Marks">Those that can be drawn, at most <see cref="Most"/>.</param>
/// <param name="LeftOut">How many the model gave that are not among them.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PhotoMarks(IReadOnlyList<PhotoMark> Marks, int LeftOut)
{
    /// <summary>The most marks one photo carries.</summary>
    public const int Most = 10;

    /// <summary>What each thing is called that got no mark, though it has a name to go by.</summary>
    public IReadOnlyList<string> Unplaced { get; init; } = [];

    /// <summary>
    /// Whether these are the person finder's own boxes, since the model gives no places. What it doesn't know, such as
    /// a gate, isn't missing then.
    /// </summary>
    public bool AreFound { get; init; }

    /// <summary>No marks, and none left out.</summary>
    public static PhotoMarks None { get; } = new([], 0);
}
