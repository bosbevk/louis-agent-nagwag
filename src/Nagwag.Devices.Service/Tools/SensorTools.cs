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

namespace Nagwag.Devices.Service.Tools;

/// <summary>
/// The sensors' readings, offered over MCP: who is there, by the radar and the heat sensor apart, and where it is
/// warm. Each tool is served only when its sensor is given, and answers a typed record with its schema.
/// </summary>
public sealed class SensorTools
{
    /// <summary>The radar's half of presence, asked about on its own.</summary>
    private static readonly CapabilityRule RadarAlone = new([DevicePart.Radar]);

    /// <summary>The heat sensor's half, asked about on its own.</summary>
    private static readonly CapabilityRule HeatAlone = new([DevicePart.HeatSensor]);

    /// <summary>The parts a presence reading asks.</summary>
    private static readonly DevicePart[] PresenceParts = [DevicePart.Radar, DevicePart.HeatSensor];

    /// <summary>The part a search for hotspots asks.</summary>
    private static readonly DevicePart[] Thermal = [DevicePart.ThermalSensor];

    private readonly IPresenceSensor? _presence;
    private readonly IThermalSensor? _thermal;
    private readonly HealthRegister _register;
    private readonly PartCalls _calls;

    /// <summary>
    /// The readings of whichever sensors this device has, each half of presence kept only while the register holds its
    /// sensor as ok.
    /// </summary>
    public SensorTools(IPresenceSensor? presence, IThermalSensor? thermal, HealthRegister register, PartCalls calls)
    {
        _presence = presence;
        _thermal = thermal;
        _register = register;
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

    /// <summary>What the radar and the heat sensor sense now, each on its own.</summary>
    [Description("""
        Reads whether anyone is there, as two separate readings: the radar, with whether it sees something move and
        how far away in metres, and the heat sensor, with whether it feels a body's warmth. Nothing detected is a
        reading, not an error. A sensor that isn't working gives no reading at all: its half is empty, and leftOut
        names it, with its condition and why, so an empty half never means nobody is there.
        """)]
    public async Task<PresenceReply> GetPresenceAsync(
        RequestContext<CallToolRequestParams> call, CancellationToken cancellationToken)
    {
        RequireAdmitted(call, DeviceTool.MotionGetPresence);
        var reading = await _calls.RunAsync(PresenceParts, _presence!.ReadAsync, cancellationToken);
        return KeepingOnlyOkHalves(reading);
    }

    /// <summary>
    /// The reading with each half the register doesn't hold as ok taken out and named, as the register holds it. The
    /// register is asked after the read, so a sensor marked down while it was read is left out too.
    /// </summary>
    private PresenceReply KeepingOnlyOkHalves(PresenceReading reading)
    {
        var radar = _register.Check(RadarAlone);
        var heat = _register.Check(HeatAlone);
        return new PresenceReply(
            radar.IsMet ? reading.Radar : null,
            heat.IsMet ? reading.Heat : null,
            [.. radar.Failing, .. heat.Failing]);
    }

    /// <summary>The warm regions the thermal sensor sees now, in the order it found them.</summary>
    [Description("""
        Reads the warm regions the thermal sensor sees on its 32 by 24 grid, each with its column and row, its width and
        height in cells, and its peak temperature in degrees Celsius. An empty list means nothing is warm.
        """)]
    public async Task<ThermalReading> GetHotspotsAsync(
        RequestContext<CallToolRequestParams> call, CancellationToken cancellationToken)
    {
        RequireAdmitted(call, DeviceTool.ThermalGetHotspots);
        var hotspots = await _calls.RunAsync(Thermal, _thermal!.FindHotspotsAsync, cancellationToken);
        return new ThermalReading(hotspots);
    }

    /// <summary>
    /// A reading no gate let in reads nothing. Its answer is a record, so the refusal is thrown, and the SDK answers
    /// it as the tool's error, with these words.
    /// </summary>
    private static void RequireAdmitted(RequestContext<CallToolRequestParams> call, DeviceTool tool)
    {
        if (!AdmittedCall.TryFindTicket(call, tool, out _, out var notAdmitted))
            throw new McpException(notAdmitted);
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
