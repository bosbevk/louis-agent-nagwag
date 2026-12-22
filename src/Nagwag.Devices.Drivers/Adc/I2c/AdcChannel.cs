namespace Nagwag.Devices.Drivers.Adc.I2c;

/// <summary>The angle chip's four inputs, by the names printed on its board.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum AdcChannel
{
    /// <summary>The input marked A0.</summary>
    Ain0,

    /// <summary>The input marked A1.</summary>
    Ain1,

    /// <summary>The input marked A2.</summary>
    Ain2,

    /// <summary>The input marked A3.</summary>
    Ain3
}
