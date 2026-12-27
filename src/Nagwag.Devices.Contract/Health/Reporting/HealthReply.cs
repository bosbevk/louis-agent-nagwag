using Nagwag.Devices.Contract.Health.Reporting.Noticed;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Contract.Health.Reporting;

/// <summary>
/// How a device is doing, as one snapshot: the camera's operating state, whether everything it needs works, each of
/// its parts as its health stands, the work its controller stopped trying, if any, each way of watching its parts
/// that is failing now, which of its parts are pretend, how the bench's switch for a picture in Watching stands,
/// the newest event it opened, none before the first since it started, and how warm it is. It is the one shape a
/// device's health travels in, read from the device or published for the board.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
public sealed record HealthReply(
    OperatingState State,
    Readiness Readiness,
    IReadOnlyList<PartHealth> Parts,
    HeldWork? HeldWork,
    IReadOnlyList<MonitoringFault> Monitoring,
    IReadOnlyList<DevicePart> PretendParts,
    SwitchState PicturesInWatching,
    NoticedEvent? NewestEvent,
    WarmthReply Warmth)
{
    /// <summary>The one address every device serves its health at, read through MCP's resources/read.</summary>
    public const string Address = "nagwag://health";
}
