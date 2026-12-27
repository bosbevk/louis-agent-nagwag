using LouisAgent.Choices;

namespace Nagwag.Devices.Service.Control.Presence;

/// <summary>
/// What the presence sensors' readings say changed. In a state, someone sensed is said once for each visit and gone at
/// most once for each, in the zone and left at most once in all.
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
