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

    /// <summary>The hardware didn't answer its driver.</summary>
    [WireName("no_response")] NoResponse,

    /// <summary>What it read failed its checks.</summary>
    [WireName("bad_readings")] BadReadings,

    /// <summary>Where the head points can no longer be trusted.</summary>
    [WireName("position_lost")] PositionLost,

    /// <summary>The hardware says it is too hot.</summary>
    [WireName("overheated")] Overheated,

    /// <summary>Nobody can tell how hot it is, so it does less than it could.</summary>
    [WireName("heat_unread")] HeatUnread,

    /// <summary>It can't be switched off: its program won't end, or it stays on with none there.</summary>
    [WireName("cannot_close")] CannotClose,

    /// <summary>Nobody can see whether the camera is off, so a stop over its heat won't end by itself.</summary>
    [WireName("camera_off_unseen")] CameraOffUnseen,

    /// <summary>Another program than the device's own is using it.</summary>
    [WireName("in_use")] InUse,

    /// <summary>Any other fault the hardware reports.</summary>
    [WireName("hardware_fault")] HardwareFault,

    /// <summary>Its driver tripped on too much current, and holds it off until the trip clears.</summary>
    [WireName("over_current")] OverCurrent,

    /// <summary>
    /// Its driver locked it out: after repeated trips, repeated faults or lost evidence, until a person recommissions
    /// it or, where the part has no recommissioning yet, the device restarts; or by an inhibit or a stop, which only a
    /// restart clears.
    /// </summary>
    [WireName("protection_lockout")] ProtectionLockout,

    /// <summary>Its driver didn't answer within the deadline the device service set.</summary>
    [WireName("driver_timed_out")] DriverTimedOut
}
