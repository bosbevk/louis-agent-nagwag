namespace Nagwag.Devices.Contract.Health.Reporting;

/// <summary>
/// A way of watching that is failing now, and the parts it can't see because of it. It never changes how those parts
/// stand: their last known health is kept beside it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record MonitoringFault
{
    /// <summary>
    /// A failing way of watching and the parts it leaves unseen. A kind or a part that isn't one of the contract's
    /// codes is refused.
    /// </summary>
    public MonitoringFault(MonitoringKind monitor, IReadOnlyList<DevicePart> parts)
    {
        // Only the contract's own codes travel, so nothing else can leave the device in a fault.
        if (!Enum.IsDefined(monitor))
            throw new ArgumentException(null, nameof(monitor));
        if (!parts.All(Enum.IsDefined))
            throw new ArgumentException(null, nameof(parts));

        Monitor = monitor;
        Parts = parts;
    }

    /// <summary>The way of watching that is failing.</summary>
    public MonitoringKind Monitor { get; }

    /// <summary>The parts it can't see now.</summary>
    public IReadOnlyList<DevicePart> Parts { get; }
}
