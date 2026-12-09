namespace Nagwag.Devices.Drivers.InfraredLights.History.Trips;

/// <summary>Which protection tripped, each counted toward its own lockout.</summary>
public enum TripKind
{
    /// <summary>The lights drew more current than their limit.</summary>
    OverCurrent,

    /// <summary>The board grew too hot while the lights may have been the cause.</summary>
    Heat
}
