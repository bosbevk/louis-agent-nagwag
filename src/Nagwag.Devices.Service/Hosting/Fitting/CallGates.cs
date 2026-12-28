using ModelContextProtocol.Server;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;

namespace Nagwag.Devices.Service.Hosting.Fitting;

/// <summary>
/// The two gates in front of everything a caller asks, one for tool calls and one for resource reads, with the
/// permissions the tool gate decides by.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
internal static class CallGates
{
    /// <summary>
    /// Puts both gates in front of the MCP server. The camera's own permissions hold, opened for a picture in Watching
    /// only when these settings leave that switch on and these parts allow it.
    /// </summary>
    public static void Register(IServiceCollection services, IConfiguration configuration, FittedParts parts)
    {
        // The switch is read once, here, while the host is built, so a setting that changes later opens nothing. The
        // health and the start's log tell of this same reading, so what they say is what the gate goes by.
        var pictures = PictureSwitch.ReadFrom(configuration, parts.FlowIsPretend, parts.HasARealMotor);
        services.AddSingleton(pictures);
        services.AddSingleton(
            pictures.IsOn ? CallPermissions.Camera.WithPicturesInWatching() : CallPermissions.Camera);

        // Every tool call passes the gate first, which lets in only what the camera's state allows, under its ticket.
        services.AddSingleton<ToolGate>();
        services.AddOptions<McpServerOptions>()
            .Configure<ToolGate>((server, gate) => server.Filters.Request.CallToolFilters.Add(gate.Guard));

        // Every resource read passes the read gate, which lets in only a resource it has a rule for.
        services.AddSingleton<ReadGate>();
        services.AddOptions<McpServerOptions>()
            .Configure<ReadGate>((server, gate) => server.Filters.Request.ReadResourceFilters.Add(gate.Guard));
    }
}
