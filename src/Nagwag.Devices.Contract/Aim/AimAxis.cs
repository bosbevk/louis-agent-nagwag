using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Aim;

/// <summary>
/// One of a head's two axes, each with the name it travels by, so code that moves or checks one axis says which.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum AimAxis
{
    /// <summary>Left and right, negative to the left.</summary>
    [WireName("pan")] Pan,

    /// <summary>Down and up, negative downward.</summary>
    [WireName("tilt")] Tilt
}
