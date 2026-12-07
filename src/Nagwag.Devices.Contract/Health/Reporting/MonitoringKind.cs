using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Health.Reporting;

/// <summary>
/// One way the device watches its own parts, named by the code it travels by when that watching fails, so whoever
/// reads the health can tell a part that is down from one nobody can see right now.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum MonitoringKind
{
    /// <summary>Sampling the radar and the heat sensor for presence keeps failing.</summary>
    [WireName("presence_sampling_failed")] PresenceSampling,

    /// <summary>Asking a driver how its parts are doing keeps failing.</summary>
    [WireName("health_check_failed")] HealthCheck
}
