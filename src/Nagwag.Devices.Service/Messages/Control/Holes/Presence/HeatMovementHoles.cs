namespace Nagwag.Devices.Service.Messages.Control.Holes.Presence;

/// <summary>How many new movements the heat sensor has counted since it was started.</summary>
public sealed record HeatMovementHoles(long Count);
