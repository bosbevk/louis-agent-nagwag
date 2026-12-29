namespace Nagwag.Packs.Watch.Noticing.State;

/// <summary>
/// What the Eye's sensors say now, taken together. The higher one wins, so one sensor that notices is enough, and one
/// that can't be heard never counts as nothing.
/// </summary>
internal enum SensorsNow
{
    /// <summary>No sensor can be heard, so nobody knows whether anybody is there.</summary>
    Out,

    /// <summary>A sensor notices nothing while another can't be heard, so it isn't quiet.</summary>
    PartlyOut,

    /// <summary>Every sensor has noticed nothing for as long as it holds, and each is heard.</summary>
    Nothing,

    /// <summary>A sensor notices something, or did so a moment ago.</summary>
    Notices
}
