using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Health;

/// <summary>
/// Why a part isn't ok, as a code the device owns, with the name it travels by. It never carries a driver's own words,
/// which stay in the device's own log.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum PartReason
{
    /// <summary>Its first health check hasn't finished yet.</summary>
    [WireName("not_checked_yet")] NotCheckedYet,

    /// <summary>The device has no such hardware.</summary>
    [WireName("not_fitted")] NotFitted,

    /// <summary>Nothing can watch its health.</summary>
    [WireName("not_monitored")] NotMonitored,

    /// <summary>The hardware is fitted, but no driver can use it.</summary>
    [WireName("no_driver")] NoDriver,

    /// <summary>The hardware didn't answer.</summary>
    [WireName("no_response")] NoResponse,

    /// <summary>What it read failed its checks.</summary>
    [WireName("bad_readings")] BadReadings,

    /// <summary>Where the head points can no longer be trusted.</summary>
    [WireName("position_lost")] PositionLost,

    /// <summary>The hardware says it is too hot.</summary>
    [WireName("overheated")] Overheated,

    /// <summary>Any other fault the hardware reports.</summary>
    [WireName("hardware_fault")] HardwareFault
}
