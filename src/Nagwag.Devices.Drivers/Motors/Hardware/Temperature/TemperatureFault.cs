using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.Motors.Hardware.Temperature;

/// <summary>Why a probe gave no temperature, as a code the driver turns into the head's health.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum TemperatureFault
{
    /// <summary>No answer came from it, as when it is pulled out, its wire is cut or its file can't be read.</summary>
    [WireName("probe_missing")] ProbeMissing,

    /// <summary>Its line stays at one level, as one shorted to ground does.</summary>
    [WireName("line_dead")] LineDead,

    /// <summary>What came isn't a whole answer, or doesn't fit the probe's own check byte.</summary>
    [WireName("check_failed")] CheckFailed,

    /// <summary>Two bytes that never change in a genuine probe are wrong, as in some copies of it.</summary>
    [WireName("fixed_bytes_wrong")] FixedBytesWrong,

    /// <summary>It gave the value it holds from power on until it has first measured.</summary>
    [WireName("power_on_value")] PowerOnValue,

    /// <summary>It gave a temperature its maker says it can't measure.</summary>
    [WireName("out_of_range")] OutOfRange
}
