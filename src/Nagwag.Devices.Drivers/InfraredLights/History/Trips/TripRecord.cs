using Nagwag.Devices.Drivers.InfraredLights.Loop;

namespace Nagwag.Devices.Drivers.InfraredLights.History.Trips;

/// <summary>One trip, kept with the running time it happened at, so its window survives a restart.</summary>
public sealed record TripRecord(TripKind Kind, RunningTime At);
