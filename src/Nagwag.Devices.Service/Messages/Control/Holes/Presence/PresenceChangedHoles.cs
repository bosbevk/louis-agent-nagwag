using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.Messages.Control.Holes.Presence;

/// <summary>
/// A presence change by its wire name, the state the reading was taken in, and what the radar and the heat sensor
/// each said, by their wire names.
/// </summary>
public sealed record PresenceChangedHoles(string Change, OperatingState State, string Radar, string HeatSensor);
