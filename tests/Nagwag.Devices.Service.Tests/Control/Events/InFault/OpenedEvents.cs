using System.Text.Json;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Control.Events.InFault;

/// <summary>
/// The events a camera opened, read back from its log as a person counts them: one line each, with its id.
/// </summary>
internal static class OpenedEvents
{
    /// <summary>What stands before the event's id in such a line.</summary>
    private const string Opening = "The camera opened event ";

    /// <summary>The line of each event opened so far, in order.</summary>
    public static IReadOnlyList<string> LinesIn(RecordingLogger<EventLedger> logger) =>
    [
        .. logger.Lines.Select(line => line.Text).Where(text => text.StartsWith(Opening, StringComparison.Ordinal))
    ];

    /// <summary>The id of the event this line tells of.</summary>
    public static DeviceEventId IdIn(string line)
    {
        var id = line[Opening.Length..].Split(' ')[0];
        return JsonSerializer.Deserialize<DeviceEventId>($"\"{id}\"");
    }

    /// <summary>The line of this event, noticed in this state by the radar alone.</summary>
    public static string LineOf(DeviceEventId id, OperatingState noticedIn) =>
        $"{Opening}{id} in {noticedIn}, noticed by radar.";
}
