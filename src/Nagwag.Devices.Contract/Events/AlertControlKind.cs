using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Events;

/// <summary>What an authorised alert control asks of the camera, each with the name it travels by.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum AlertControlKind
{
    /// <summary>Enter alert mode, for this request.</summary>
    [WireName("request")] Request,

    /// <summary>End the request this control names, and only it.</summary>
    [WireName("clear")] Clear
}
