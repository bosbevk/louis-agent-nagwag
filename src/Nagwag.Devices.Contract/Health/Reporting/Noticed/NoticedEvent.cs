using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Contract.Health.Reporting.Noticed;

/// <summary>
/// The newest event the Eye opened: its id, when it was noticed, which sensors noticed it, and whether it is the event
/// that drives the Eye at the moment of the read.
/// </summary>
/// <remarks>
/// A no in <c>IsDriving</c> never says that nobody is there, that the area is quiet or that the event is over: the Eye
/// may be in Alert or in Fault, the event may be waiting its turn, and only the siren's board finishes an event. A yes
/// never says that somebody is still there. No alarm and no record of events may rest on this.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0002-tools-over-mcp-events-over-mqtt.md">decision record 0002: tools over MCP, events over MQTT</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0009-an-event-is-written-down-before-it-is-answered.md">decision record 0009: an event is written down before it is answered</seealso>
public sealed record NoticedEvent(
    DeviceEventId EventId,
    [property: JsonConverter(typeof(UtcTimeConverter))] DateTimeOffset NoticedAtUtc,
    IReadOnlyList<DevicePart> NoticedBy,
    bool IsDriving);
