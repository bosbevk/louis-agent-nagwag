using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Health;

/// <summary>How a part of a device is doing, with the name it travels by.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum PartCondition
{
    /// <summary>It works.</summary>
    [WireName("ok")] Ok,

    /// <summary>It works, but less well than it should.</summary>
    [WireName("degraded")] Degraded,

    /// <summary>It doesn't work, or hasn't been checked yet.</summary>
    [WireName("unavailable")] Unavailable,

    /// <summary>The device has no such part.</summary>
    [WireName("not_fitted")] NotFitted,

    /// <summary>
    /// The part is there, but no driver answers for it yet, so nothing has looked: neither ok nor a fault.
    /// </summary>
    [WireName("not_monitored")] NotMonitored
}
