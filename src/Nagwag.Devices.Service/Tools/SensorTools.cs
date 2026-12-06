using System.ComponentModel;
using LouisAgent.Choices;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Thermal;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Devices.Service.Tools;

/// <summary>
/// The sensors' readings, offered over MCP: who is there, by the radar and the heat sensor apart, and where it is
/// warm. Each tool is served only when its sensor is given, and answers a typed record with its schema.
/// </summary>
public sealed class SensorTools
{
    private readonly IPresenceSensor? _presence;
    private readonly IThermalSensor? _thermal;

    /// <summary>The readings of whichever sensors this device has.</summary>
    public SensorTools(IPresenceSensor? presence, IThermalSensor? thermal)
    {
        _presence = presence;
        _thermal = thermal;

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
        reading, not an error.
        """)]
    public Task<PresenceReading> GetPresenceAsync(CancellationToken cancellationToken) =>
        _presence!.ReadAsync(cancellationToken);

    /// <summary>The warm regions the thermal sensor sees now, in the order it found them.</summary>
    [Description("""
        Reads the warm regions the thermal sensor sees on its 32 by 24 grid, each with its column and row, its width and
        height in cells, and its peak temperature in degrees Celsius. An empty list means nothing is warm.
        """)]
    public async Task<ThermalReading> GetHotspotsAsync(CancellationToken cancellationToken)
    {
        var hotspots = await _thermal!.FindHotspotsAsync(cancellationToken);
        return new ThermalReading(hotspots);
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
