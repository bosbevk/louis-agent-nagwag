namespace Nagwag.Devices.Drivers.Presence.Radar;

/// <summary>
/// Whether the radar says someone is there, by its frames or its line, and how far in metres; no distance when only
/// its line says so and no good frame measured one.
/// </summary>
/// <param name="Detected">Whether the radar's frames or its line say someone is there.</param>
/// <param name="Metres">How far, as its last good frame measured it; none when no frame did.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record RadarSighting(bool Detected, double? Metres);
