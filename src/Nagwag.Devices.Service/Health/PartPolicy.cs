namespace Nagwag.Devices.Service.Health;

/// <summary>
/// What a device's profile says of one of its parts: needed, welcome, or not yet answered for by any driver.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum PartPolicy
{
    /// <summary>
    /// The device can't work without it: a missing one stops the service, and a failed one is a fault.
    /// </summary>
    Required,

    /// <summary>The device works without it, or with another part of the same capability.</summary>
    Optional,

    /// <summary>
    /// The device has it, but no driver answers for it yet, so its health is never claimed either way.
    /// </summary>
    NotMonitored
}
