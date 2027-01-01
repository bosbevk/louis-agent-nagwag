namespace Nagwag.Packs.Watch.Movements.Waking.Told.Seen;

/// <summary>Who the person finder has in the newest photo that it looked at.</summary>
/// <param name="At">When that photo was taken, in UTC.</param>
/// <param name="Shown">Who it shows, when and where, in one sentence; empty when it shows nobody.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record FoundLately(DateTimeOffset At, string Shown)
{
    /// <summary>When the last photo with somebody was taken, when the newest is without them; none else.</summary>
    public DateTimeOffset? LastAt { get; init; }

    /// <summary>Who that one shows, in the same words; empty with no such photo.</summary>
    public string Last { get; init; } = "";

    /// <summary>Whether more than one photo since that one shows nobody.</summary>
    public bool IsGone { get; init; }
}
