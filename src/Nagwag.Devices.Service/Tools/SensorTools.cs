using System.ComponentModel;
using LouisAgent.Choices;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Thermal;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Presence;

namespace Nagwag.Devices.Service.Tools;

/// <summary>
/// The sensors' readings, offered over MCP: who is there, by the radar and the heat sensor apart, and where it is
/// warm. Each tool is served only when its sensor is given, and answers a typed record with its schema.
/// </summary>
public sealed class SensorTools
{
    /// <summary>The parts a presence reading asks.</summary>
    private static readonly DevicePart[] PresenceParts = [DevicePart.Radar, DevicePart.HeatSensor];

    /// <summary>The part a search for hotspots asks.</summary>
    private static readonly DevicePart[] Thermal = [DevicePart.ThermalSensor];

    private readonly IPresenceSensor? _presence;
    private readonly IThermalSensor? _thermal;
    private readonly PresenceEvidence _evidence;
    private readonly PartCalls _calls;

    /// <summary>
    /// The readings of whichever sensors this device has, each half of presence kept only when its sensor's trust holds
    /// across the read.
    /// </summary>
    public SensorTools(
        IPresenceSensor? presence, IThermalSensor? thermal, PresenceEvidence evidence, PartCalls calls)
    {
        _presence = presence;
        _thermal = thermal;
        _evidence = evidence;
        _calls = calls;

        List<McpServerTool> served = [];
        if (presence is not null)
            served.Add(ReadingTool(nameof(GetPresenceAsync), DeviceTool.MotionGetPresence, "motion.get_presence"));
        if (thermal is not null)
            served.Add(ReadingTool(nameof(GetHotspotsAsync), DeviceTool.ThermalGetHotspots, "thermal.get_hotspots"));
        ServerTools = served;
    }

    /// <summary>The tools, as an MCP server lists and calls them.</summary>
    public IReadOnlyList<McpServerTool> ServerTools { get; }

    /// <summary>
    /// What the radar and the heat sensor sense now, each on its own, a half answered only when its sensor's trust
    /// holds across the read.
    /// </summary>
    [Description("""
        Reads whether anyone is there, as two separate readings: the radar, with whether it sees something move and
        how far away in metres, and the heat sensor, with whether it feels a body's warmth. Nothing detected is a
        reading, not an error. A sensor that isn't working gives no reading at all: its half is empty, and leftOut
        names it, with its condition and why. A sensor whose health check can't see it now gives no reading either,
        even if its last health was ok: its half is empty, and unseen names it. leftOut and unseen say how each sensor
        stands after the read. A sensor whose trust changed between the checks taken just before and just after the
        read gives no reading this time, even if it is ok and seen now: its half is empty, and
        changedDuringRead names it. That is no hardware failure, and asking again gives a fresh reading. A sensor
        can be named in more than one of these. An empty half is never evidence that nobody is there, nor that
        someone is: read leftOut, unseen and changedDuringRead to know why it is empty.
        """)]
    public async Task<PresenceReply> GetPresenceAsync(
        RequestContext<CallToolRequestParams> call, CancellationToken cancellationToken)
    {
        using var callOrState = JoinedToItsState(call, DeviceTool.MotionGetPresence, cancellationToken);
        var before = _evidence.TrustNow();
        var reading = await _calls.RunAsync(PresenceParts, _presence!.ReadAsync, callOrState.Token);

        // A driver that answers after the call or its state ended answers for a state the camera has left.
        callOrState.Token.ThrowIfCancellationRequested();
        return _evidence.KeepTrustedHalves(before, reading);
    }

    /// <summary>The warm regions the thermal sensor sees now, in the order it found them.</summary>
    [Description("""
        Reads the warm regions the thermal sensor sees on its 32 by 24 grid, each with its column and row, its width and
        height in cells, and its peak temperature in degrees Celsius. An empty list means nothing is warm.
        """)]
    public async Task<ThermalReading> GetHotspotsAsync(
        RequestContext<CallToolRequestParams> call, CancellationToken cancellationToken)
    {
        using var callOrState = JoinedToItsState(call, DeviceTool.ThermalGetHotspots, cancellationToken);
        var hotspots = await _calls.RunAsync(Thermal, _thermal!.FindHotspotsAsync, callOrState.Token);

        // A driver that answers after the call or its state ended answers for a state the camera has left.
        callOrState.Token.ThrowIfCancellationRequested();
        return new ThermalReading(hotspots);
    }

    /// <summary>
    /// The call's token joined to the lease of the state the gate let it in under, so the sensor stops when either
    /// ends, and a reading answered after either ended is dropped. A reading no gate let in reads nothing: its answer
    /// is a record, so the refusal is thrown, and the SDK answers it as the tool's error, with these words.
    /// </summary>
    private static CancellationTokenSource JoinedToItsState(
        RequestContext<CallToolRequestParams> call, DeviceTool tool, CancellationToken cancellationToken)
    {
        if (!AdmittedCall.TryFindTicket(call, tool, out var ticket, out var notAdmitted))
            throw new McpException(notAdmitted);

        return CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, ticket.Lease);
    }

    /// <summary>
    /// A reading's tool: it only looks, destroys nothing, reads the same twice, and reads the world outside; its
    /// answer is its record as structured content, with the record's schema.
    /// </summary>
    private McpServerTool ReadingTool(string method, DeviceTool name, string title)
    {
        var reading = new McpServerToolCreateOptions
        {
            Name = name.Wire(),
            Title = title,
            ReadOnly = true,
            Destructive = false,
            Idempotent = true,
            OpenWorld = true,
            UseStructuredContent = true
        };
        return McpServerTool.Create(typeof(SensorTools).GetMethod(method)!, this, reading);
    }
}
