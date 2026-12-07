using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Health.Reporting;

/// <summary>
/// Whether everything the device's profile needs is working, by what its parts have answered so far, with the name it
/// travels by.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum Readiness
{
    /// <summary>Nothing needed has failed, but something needed hasn't answered yet.</summary>
    [WireName("waiting")] Waiting,

    /// <summary>Every required part answered ok, and every required capability has a part that did.</summary>
    [WireName("ready")] Ready,

    /// <summary>A required part answered that it isn't ok, or every part of a required capability did.</summary>
    [WireName("lost")] Lost
}
