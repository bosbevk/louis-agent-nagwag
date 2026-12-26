using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Health.Reporting.Switches;

/// <summary>
/// Whether a switch of the bench is in force and, when it isn't, why not, with the name it travels by. Only
/// <see cref="On"/> opens anything.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum SwitchState
{
    /// <summary>Nobody turned it on.</summary>
    [WireName("off")] Off,

    /// <summary>It was turned on, and nothing stands in its way.</summary>
    [WireName("on")] On,

    /// <summary>It was turned on, but the device has a real motor.</summary>
    [WireName("off_with_a_motor")] OffWithAMotor,

    /// <summary>It was turned on, but the device's event flow isn't the pretend one.</summary>
    [WireName("off_beside_this_flow")] OffBesideThisFlow,

    /// <summary>
    /// What its setting says is neither true nor false, or a value, a null or an empty object stands where the whole
    /// section of its settings belongs.
    /// </summary>
    [WireName("off_unreadable")] OffUnreadable
}
