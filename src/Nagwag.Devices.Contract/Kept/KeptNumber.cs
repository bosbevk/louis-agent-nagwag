namespace Nagwag.Devices.Contract.Kept;

/// <summary>
/// The number of one photo the Eye took for a watch: the start it was taken in, and its place among that start's
/// photos, from 1. No two photos ever share one, and only numbers of the same start have an order.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record KeptNumber
{
    /// <summary>The number at this place in this start. A start with no name, or a place under 1, is refused.</summary>
    public KeptNumber(StartName start, long place)
    {
        if (!start.IsValid)
            throw new ArgumentException(null, nameof(start));
        ArgumentOutOfRangeException.ThrowIfLessThan(place, 1);

        Start = start;
        Place = place;
    }

    /// <summary>The start it was taken in.</summary>
    public StartName Start { get; }

    /// <summary>Its place among that start's photos, the first one 1.</summary>
    public long Place { get; }

    /// <summary>Whether both were given in one start. When not, the Eye was started again between them.</summary>
    public bool IsFromSameStartAs(KeptNumber other) => Start == other.Start;

    /// <summary>
    /// Whether this one was given later than the other. Two starts have no order, so asking it across them is refused.
    /// </summary>
    public bool IsAfter(KeptNumber other) =>
        IsFromSameStartAs(other) ? Place > other.Place : throw new ArgumentException(null, nameof(other));
}
