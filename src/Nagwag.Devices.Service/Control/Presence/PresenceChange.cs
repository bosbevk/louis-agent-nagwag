namespace Nagwag.Devices.Service.Control.Presence;

/// <summary>What the presence sensors' readings say changed, at most once each in a state.</summary>
public enum PresenceChange
{
    /// <summary>The radar or the heat sensor senses someone.</summary>
    Sensed,

    /// <summary>Neither has sensed anyone for the corroboration window.</summary>
    Gone,

    /// <summary>The radar sees someone within the interaction distance.</summary>
    InZone,

    /// <summary>The radar hasn't seen anyone within the interaction distance for the corroboration window.</summary>
    Left
}
