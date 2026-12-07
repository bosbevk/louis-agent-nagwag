using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;

namespace Nagwag.Devices.Contract.Presence;

/// <summary>
/// What the presence tool answers: each sensor's reading while that sensor is ok and its health check can see it. A
/// sensor that isn't ok gives no reading and its health in what was left out, and one its health check can't see
/// gives none either and is named in what is unseen, so whoever reads it never takes a missing half for "nothing
/// there". A sensor whose trust changed between the snapshots taken before and after the read gives none this time,
/// and is named in what changed during the read. The lists say different things of a sensor, so one can be in more
/// than one.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: a presence reading counts only while its health check can see its sensor</seealso>
public sealed record PresenceReply(
    RadarReading? Radar,
    HeatReading? Heat,
    IReadOnlyList<PartHealth> LeftOut,
    IReadOnlyList<MonitoringFault> Unseen,
    IReadOnlyList<DevicePart> ChangedDuringRead);
