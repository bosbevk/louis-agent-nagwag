using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Camera.Watching;

/// <summary>
/// Why a watch may not have the camera open, by the name it travels by. None of them says that nobody is there.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public enum WatchReason
{
    /// <summary>The heat slows or stops the camera.</summary>
    [WireName("heat")] Heat,

    /// <summary>Nobody can tell how warm the camera is, which counts as too hot.</summary>
    [WireName("heat_unread")] HeatUnread,

    /// <summary>The state the Eye is in allows no photo.</summary>
    [WireName("device_state")] DeviceState,

    /// <summary>Nobody asked for the watch in time, or at all.</summary>
    [WireName("not_renewed")] NotRenewed,

    /// <summary>The sensors work, and none of them noticed anything lately.</summary>
    [WireName("no_sign")] NoSign,

    /// <summary>
    /// Only one sensor still notices something, and nothing new for too long. Nobody can tell whether somebody is
    /// there.
    /// </summary>
    [WireName("one_sensor_alone")] OneSensorAlone,

    /// <summary>Only one sensor noticed a new movement, and what one alone may have in an hour is used up.</summary>
    [WireName("one_sensor_used_up")] OneSensorUsedUp,

    /// <summary>
    /// None of them noticed anything lately, and the radar's word doesn't count, so somebody may be there unnoticed.
    /// </summary>
    [WireName("sensors_not_counted")] SensorsNotCounted
}
