namespace Nagwag.Packs.Watch.Photos.Streaming;

/// <summary>How the Eye's queue is read.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record StreamLimits
{
    /// <summary>What the program runs with.</summary>
    public static StreamLimits Default { get; } = new();

    /// <summary>
    /// How often the Eye is asked for the watch to go on. It holds for ten seconds, so one lost ask doesn't end it.
    /// </summary>
    public TimeSpan RenewEvery { get; init; } = TimeSpan.FromSeconds(3);

    /// <summary>
    /// How long the Eye's camera stays open after an ask, a little less than the Eye's own ten seconds.
    /// </summary>
    public TimeSpan HoldsFor { get; init; } = TimeSpan.FromSeconds(9.5);

    /// <summary>How often the queue is looked at, as often as the Eye takes a photo.</summary>
    public TimeSpan ReadEvery { get; init; } = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// How many more photos a movement's first read goes back than an open camera should have taken since. They are
    /// two seconds' worth, so the first is surely an old one though the read itself took nearly that long.
    /// </summary>
    public int MoreToBeSafe { get; init; } = 5;

    /// <summary>
    /// The most numbers a movement's first read goes back further while it meets none but missing photos. One read of
    /// the Eye brings no more photos than this, so at most one of them has old ones.
    /// </summary>
    public int StepInAGap { get; init; } = 4;

    /// <summary>The longest one word with the Eye may take before the line counts as lost.</summary>
    public TimeSpan CallTime { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>How long after a lost line the next one is opened.</summary>
    public TimeSpan AgainAfter { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>How many lines in a row may be lost before the watch goes on with single photos.</summary>
    public int MostLost { get; init; } = 10;

    /// <summary>
    /// How long the Eye may say that it doesn't allow it. Its first answer is always no, since nobody had asked before.
    /// </summary>
    public TimeSpan AllowedWithin { get; init; } = TimeSpan.FromSeconds(3);

    /// <summary>
    /// How long nothing new comes before the queue counts as empty at the end. A photo may still wait for its strip.
    /// </summary>
    public TimeSpan EmptyAfter { get; init; } = TimeSpan.FromSeconds(2);
}
