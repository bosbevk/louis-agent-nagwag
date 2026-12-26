using LouisAgent.Choices;

namespace Nagwag.Devices.Service.Control.Presence;

/// <summary>
/// What the presence sensors' readings say changed. Each is said once in a state, but for someone sensed, which a new
/// visit in the same state says again.
/// </summary>
public enum PresenceChange
{
    /// <summary>The radar or the heat sensor senses someone.</summary>
    [WireName("sensed")] Sensed,

    /// <summary>Neither has sensed anyone for the corroboration window.</summary>
    [WireName("gone")] Gone,

    /// <summary>The radar sees someone within the interaction distance.</summary>
    [WireName("in_zone")] InZone,

    /// <summary>The radar hasn't seen anyone within the interaction distance for the corroboration window.</summary>
    [WireName("left")] Left
}
