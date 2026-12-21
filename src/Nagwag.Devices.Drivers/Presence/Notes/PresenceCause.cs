using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.Presence.Notes;

/// <summary>
/// What the watch over a part of the presence sensor found, as a code the program can log in its own words: the heat
/// sensor's line stuck high, its fault cleared, or its faults locking it out.
/// </summary>
public enum PresenceCause
{
    /// <summary>The heat sensor's line stayed high past its bound: a fault, counted toward the lockout.</summary>
    [WireName("fault")] Fault,

    /// <summary>The heat sensor's line read low for the whole clearing hold, so its fault cleared.</summary>
    [WireName("cleared")] Cleared,

    /// <summary>Too many heat sensor faults within the window: locked out until the service restarts.</summary>
    [WireName("latched")] Latched
}
