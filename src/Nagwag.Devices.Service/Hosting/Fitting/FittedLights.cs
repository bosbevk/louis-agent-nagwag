using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Service.Control.Lights;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Lights.Reporting;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Hosting.Fitting;

/// <summary>
/// What the infrared lights bring to the service once they are fitted: their settings, the log their notes go to,
/// their driver, the one turn every switch takes, their tool, their reading, and the controller's own use of them.
/// Lights come with a camera today: the only profile requires one, and a device without one is refused before its
/// container is built.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: the shape of a builder</seealso>
internal static class FittedLights
{
    /// <summary>
    /// Holds the lights, made by the factory given, with the settings that say where their history lives and the log
    /// their notes go to; their turn, with the camera's scene reads and the controller's lights beside it; and their
    /// tool and reading, served beside the other parts'.
    /// </summary>
    public static void Register(IServiceCollection services, Func<IServiceProvider, IInfraredLights> lights)
    {
        services.AddOptions<LightsOptions>().BindConfiguration(LightsOptions.Section);
        services.AddSingleton<ProtectionLog>();
        services.AddSingleton(lights);
        services.AddSingleton<LightsTurn>();
        services.AddSingleton<SceneReads>();
        services.AddSingleton<ControllerLights>();
        services.AddSingleton<LightsTools>();
        services.AddOptions<McpServerOptions>()
            .Configure<LightsTools>((server, lightsTools) => FittedParts.AddTools(server, lightsTools.ServerTools));
        services.AddSingleton<LightsResource>();
        services.AddOptions<McpServerOptions>().Configure<LightsResource>(FittedParts.AddResource);
    }
}
