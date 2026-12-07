namespace Nagwag.Devices.Contract.Health;

/// <summary>
/// How one part of a device is doing, and why when it isn't ok, as a code. A part that isn't ok always says why, so
/// whoever reads it can tell a fault from a part that was never checked, and one that is ok never gives a reason.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PartHealth
{
    /// <summary>
    /// A part's health. A number that isn't one of the parts, conditions or reasons is refused, and so is one that
    /// isn't ok with no reason, or is ok with a reason.
    /// </summary>
    public PartHealth(DevicePart part, PartCondition condition, PartReason? reason)
    {
        // The part and its condition each travel by a name of their own, so a number that is neither is refused.
        if (!Enum.IsDefined(part))
            throw new ArgumentException(null, nameof(part));
        if (!Enum.IsDefined(condition))
            throw new ArgumentException(null, nameof(condition));

        // A reason is given exactly when the part isn't ok, and it is one of the codes, so nothing else can travel.
        var isOk = condition == PartCondition.Ok;
        if (isOk == reason.HasValue || (reason is { } code && !Enum.IsDefined(code)))
            throw new ArgumentException(null, nameof(reason));

        Part = part;
        Condition = condition;
        Reason = reason;
    }

    /// <summary>The part.</summary>
    public DevicePart Part { get; }

    /// <summary>How it is doing.</summary>
    public PartCondition Condition { get; }

    /// <summary>Why it isn't ok; none when it is.</summary>
    public PartReason? Reason { get; }

    /// <summary>A part that works.</summary>
    public static PartHealth Ok(DevicePart part) => new(part, PartCondition.Ok, null);
}
