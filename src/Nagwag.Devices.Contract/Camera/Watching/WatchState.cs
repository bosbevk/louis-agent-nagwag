using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Camera.Watching;

/// <summary>What a watch may have of the camera now, by the name it travels by.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum WatchState
{
    /// <summary>The camera may not be open for a watch, and the reason says why.</summary>
    [WireName("not_allowed")] NotAllowed,

    /// <summary>The camera may be kept open.</summary>
    [WireName("open")] Open,

    /// <summary>The camera is too warm to be kept open, and may take single photos with a rest after each.</summary>
    [WireName("slowed")] Slowed,

    /// <summary>The heat allows no photos at all.</summary>
    [WireName("stopped")] Stopped
}
