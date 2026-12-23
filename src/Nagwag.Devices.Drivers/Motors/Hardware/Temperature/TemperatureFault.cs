using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.Motors.Hardware.Temperature;

/// <summary>Why a probe gave no temperature, as a code the driver turns into the head's health.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum TemperatureFault
{
    /// <summary>There is no probe to read.</summary>
    [WireName("probe_missing")] ProbeMissing,

    /// <summary>Its line carries nothing, as one that is cut or shorted does.</summary>
    [WireName("line_dead")] LineDead,

    /// <summary>What came over the line isn't what the probe sent.</summary>
    [WireName("check_failed")] CheckFailed,

    /// <summary>It gave the value it holds from power on until it has first measured.</summary>
    [WireName("power_on_value")] PowerOnValue,

    /// <summary>It gave a temperature its maker says it can't measure.</summary>
    [WireName("out_of_range")] OutOfRange
}
