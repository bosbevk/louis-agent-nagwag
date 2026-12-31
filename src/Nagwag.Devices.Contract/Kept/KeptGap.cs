namespace Nagwag.Devices.Contract.Kept;

/// <summary>
/// Numbers in a row that have no photo, both ends included, and the one reason for all of them.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record KeptGap
{
    /// <summary>The gap between these two. Ends of two starts, or a last one before the first, are refused.</summary>
    public KeptGap(KeptNumber first, KeptNumber last, GapReason reason)
    {
        if (first.IsAfter(last))
            throw new ArgumentException(null, nameof(last));

        First = first;
        Last = last;
        Reason = reason;
    }

    /// <summary>The first number without a photo.</summary>
    public KeptNumber First { get; }

    /// <summary>The last one, the same as the first when only one is missing.</summary>
    public KeptNumber Last { get; }

    /// <summary>Why there are no photos.</summary>
    public GapReason Reason { get; }

    /// <summary>How many photos are missing.</summary>
    public long CountMissing() => Last.Place - First.Place + 1;
}
