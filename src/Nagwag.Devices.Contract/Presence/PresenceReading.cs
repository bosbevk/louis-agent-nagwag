namespace Nagwag.Devices.Contract.Presence;

/// <summary>
/// What the radar and the heat sensor each said, side by side. They stay two readings, so a later check can see
/// which of them agreed.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PresenceReading(RadarReading Radar, HeatReading Heat);
