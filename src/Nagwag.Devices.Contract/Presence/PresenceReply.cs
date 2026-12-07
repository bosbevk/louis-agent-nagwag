using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Presence;

/// <summary>
/// What the presence tool answers: each sensor's reading while that sensor is ok, and for one that isn't, no reading
/// and its health in what was left out, so whoever reads it never takes a failed sensor's word for "nothing there".
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PresenceReply(RadarReading? Radar, HeatReading? Heat, IReadOnlyList<PartHealth> LeftOut);
