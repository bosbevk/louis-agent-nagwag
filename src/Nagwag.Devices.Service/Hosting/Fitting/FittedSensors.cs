using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Thermal;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Presence.Driver;
using Nagwag.Devices.Service.Presence.Wiring;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Hosting.Fitting;

/// <summary>
/// What the sensors bring to the service once they are fitted: the presence sensor, held for whoever reads it, with
/// its wiring and the log its driver's notes go to, and the sensors' readings served as tools.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: the shape of a builder</seealso>
internal static class FittedSensors
{
    /// <summary>
    /// Holds the presence sensor as it was fitted, given as it is or made by the container, and serves the readings
    /// of each sensor that is there.
    /// </summary>
    public static void Register(IServiceCollection services, ServiceDescriptor? presence, IThermalSensor? thermal)
    {
        if (presence is not null)
            AddPresence(services, presence);

        // Each half of presence is answered as the register holds its sensor, through the one filter the controller's
        // sampler reads by too, so the tools are built once it exists.
        services.AddSingleton<PresenceEvidence>();
        services.AddSingleton(provider =>
            new SensorTools(provider.GetService<IPresenceSensor>(), thermal,
                provider.GetRequiredService<PresenceEvidence>(), provider.GetRequiredService<PartCalls>(),
                provider.GetRequiredService<MovementSigns>(),
                provider.GetRequiredService<IOptions<PresenceOptions>>()));
        services.AddOptions<McpServerOptions>()
            .Configure<SensorTools>((server, sensorTools) => FittedParts.AddTools(server, sensorTools.ServerTools));
    }

    /// <summary>
    /// Holds the presence sensor for whoever else reads it, as the controller checks its numbers against its reach
    /// and its sampler reads it, with its driver's limits and the log its driver's notes go to.
    /// </summary>
    private static void AddPresence(IServiceCollection services, ServiceDescriptor presence)
    {
        services.Add(presence);
        services.AddSingleton<PresenceLog>();

        // The controller's sample period is checked against the real driver's hold, under a pretend sensor too, so a
        // period too slow for the real one is found long before the bench. The real driver is given this same object,
        // so what is checked is what it keeps to. Its settings are checked under a pretend sensor for the same reason.
        services.AddSingleton<IValidateOptions<PresenceSensorsOptions>, PresenceSensorsOptionsValidator>();
        PresenceSensorsOptions.AddTo(services).ValidateOnStart();
        services.AddSingleton(CreatePresenceLimits);

        // The wiring is checked as the service starts, under a pretend sensor too, so a misspelt pin is found long
        // before the bench.
        services.AddSingleton<IValidateOptions<PresenceWiringOptions>, PresenceWiringOptionsValidator>();
        PresenceWiringOptions.AddTo(services).ValidateOnStart();
    }

    /// <summary>The presence driver's limits, from its checked settings.</summary>
    private static PresenceLimits CreatePresenceLimits(IServiceProvider services) =>
        services.GetRequiredService<IOptions<PresenceSensorsOptions>>().Value.ToLimits();
}
