namespace Nagwag.Devices.Contract.Thermal;

/// <summary>
/// What the thermal sensor found in one look: its warm regions, in the order it found them, and none when nothing
/// is warm. A record around the list, since a tool's structured answer is always an object.
/// </summary>
public sealed record ThermalReading(IReadOnlyList<Hotspot> Hotspots);
