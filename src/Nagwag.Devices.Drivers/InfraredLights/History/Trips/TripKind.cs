using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.InfraredLights.History.Trips;

/// <summary>Which protection tripped, each counted toward its own lockout, with the name it is saved by.</summary>
public enum TripKind
{
    /// <summary>The lights drew more current than their limit.</summary>
    [WireName("over_current")] OverCurrent,

    /// <summary>The board grew too hot while the lights may have been the cause.</summary>
    [WireName("heat")] Heat
}
