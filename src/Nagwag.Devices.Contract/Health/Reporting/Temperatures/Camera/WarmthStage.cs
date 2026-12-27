using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;

/// <summary>
/// What the heat alone leaves the camera free to do, by the name it travels by. A camera that is broken may be any of
/// these, since its own health says that.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum WarmthStage
{
    /// <summary>It is cool enough for as many photos as anybody asks for.</summary>
    [WireName("normal")] Normal,

    /// <summary>One photo at a time, with a rest after each.</summary>
    [WireName("slowed")] Slowed,

    /// <summary>No photos.</summary>
    [WireName("stopped")] Stopped
}
