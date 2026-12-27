using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Health.Reporting;

/// <summary>
/// Whether everything the device's profile needs is working, by what its parts have answered and what can be seen now,
/// with the name it travels by.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum Readiness
{
    /// <summary>
    /// Nothing needed has failed, but something needed hasn't answered yet, or can't be seen now.
    /// </summary>
    [WireName("waiting")] Waiting,

    /// <summary>
    /// Every required part answered that it does its job, and every required capability has a part that did and can be
    /// seen. A part that is ok does its job, and so does a camera module that is only degraded.
    /// </summary>
    [WireName("ready")] Ready,

    /// <summary>
    /// A required part answered that it doesn't do its job, or every part of a required capability did or is missing.
    /// </summary>
    [WireName("lost")] Lost
}
