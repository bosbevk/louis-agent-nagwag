namespace Nagwag.Devices.Service.Messages.ControllerSettings.Holes;

/// <summary>
/// A start refused for an interaction distance past the radar's reach: the two, in metres, written the same in every
/// culture.
/// </summary>
public sealed record InteractionPastRadarReachHoles(string InteractionDistanceMetres, string RadarReachMetres);
