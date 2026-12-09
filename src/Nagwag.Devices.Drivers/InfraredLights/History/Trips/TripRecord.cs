using Nagwag.Devices.Drivers.InfraredLights.Loop;
using Nagwag.Devices.Drivers.InfraredLights.Notes;

namespace Nagwag.Devices.Drivers.InfraredLights.History.Trips;

/// <summary>One trip, kept with the running time it happened at, so its window survives a restart.</summary>
public sealed record TripRecord(TripKind Kind, RunningTime At)
{
    /// <summary>The lockout too many trips of this kind come to.</summary>
    public ProtectionCause RepeatedCause() => Kind switch
    {
        TripKind.OverCurrent => ProtectionCause.RepeatedOverCurrent,
        TripKind.Heat => ProtectionCause.RepeatedHeat,
        _ => throw new ArgumentOutOfRangeException(nameof(Kind))
    };
}
