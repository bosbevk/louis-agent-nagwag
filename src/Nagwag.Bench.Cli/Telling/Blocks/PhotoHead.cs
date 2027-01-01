namespace Nagwag.Bench.Cli.Telling.Blocks;

/// <summary>Which photo a line is about, and how the person reads its time.</summary>
/// <param name="Number">Which photo of this chat it is. The person never reads it.</param>
/// <param name="PhotoAt">When it was taken.</param>
/// <param name="Time">The same as the person reads it.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record PhotoHead(int Number, DateTimeOffset PhotoAt, string Time)
{
    /// <summary>
    /// Whether the line only ends what a sensor noticed, since nobody is there. Without such a sensor nothing is said.
    /// </summary>
    public bool EndsNotice { get; init; }

    /// <summary>
    /// Whether only one of the two looked at it, so its word for nobody waits for a photo both of them saw.
    /// </summary>
    public bool IsOfOne { get; init; }

    /// <summary>How many people all who answered see in it; none when nobody does, or when they don't agree.</summary>
    public int? People { get; init; }
}
