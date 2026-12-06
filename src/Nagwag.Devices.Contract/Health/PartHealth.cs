namespace Nagwag.Devices.Contract.Health;

/// <summary>
/// How one part of a device is doing, and why when it isn't ok. A part that isn't ok always says why, so whoever reads
/// it can tell a fault from a part that was never checked.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PartHealth
{
    /// <summary>A part's health. One that isn't ok with no reason is refused.</summary>
    public PartHealth(DevicePart part, PartCondition condition, string reason)
    {
        if (condition != PartCondition.Ok && string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException(null, nameof(Reason));

        Part = part;
        Condition = condition;
        Reason = reason;
    }

    /// <summary>The part.</summary>
    public DevicePart Part { get; }

    /// <summary>How it is doing.</summary>
    public PartCondition Condition { get; }

    /// <summary>Why it isn't ok; empty when it is.</summary>
    public string Reason { get; }

    /// <summary>A part that works.</summary>
    public static PartHealth Ok(DevicePart part) => new(part, PartCondition.Ok, string.Empty);
}
