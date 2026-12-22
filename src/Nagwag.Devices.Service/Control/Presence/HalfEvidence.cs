using LouisAgent.Choices;

namespace Nagwag.Devices.Service.Control.Presence;

/// <summary>What one half of a presence reading said, as the change line on the log names it.</summary>
public enum HalfEvidence
{
    /// <summary>The half counted and sensed someone.</summary>
    [WireName("seen")] Seen,

    /// <summary>The half counted and sensed nobody.</summary>
    [WireName("not_seen")] NotSeen,

    /// <summary>The half wasn't kept, so it said nothing either way.</summary>
    [WireName("not_counted")] NotCounted
}
