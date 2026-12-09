using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Health.TimedOut;

/// <summary>
/// The parts whose driver missed its deadline, each held unavailable as driver_timed_out until the program stops. A
/// hold is never lifted, so nothing a driver says later can make the part look healthy again.
/// </summary>
internal sealed class TimedOutParts
{
    private readonly HashSet<DevicePart> _held = [];

    /// <summary>Holds this part, answering whether it wasn't held already.</summary>
    public bool Hold(DevicePart part) => _held.Add(part);

    /// <summary>Whether this part is held.</summary>
    public bool Holds(DevicePart part) => _held.Contains(part);

    /// <summary>The health a held part shows.</summary>
    public static PartHealth HealthOf(DevicePart part) =>
        new(part, PartCondition.Unavailable, PartReason.DriverTimedOut);
}
