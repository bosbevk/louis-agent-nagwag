using Microsoft.Extensions.Diagnostics.HealthChecks;
using Nagwag.Devices.Contract.Health.Reporting;

namespace Nagwag.Devices.Service.Health.Reporting;

/// <summary>
/// Tells .NET's health checks how the device is doing, by the readiness it says to the outside, the same as its own
/// report's. It asks no driver and changes nothing: the register is kept fresh by the refresher.
/// </summary>
internal sealed class RegisterHealthCheck(HealthRegister register) : IHealthCheck
{
    /// <summary>The name the check is registered under.</summary>
    public const string Name = "register";

    /// <summary>Ready is healthy, waiting is degraded, and lost is unhealthy.</summary>
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        // Lost, and any readiness this check doesn't know, reads as unhealthy.
        var status = register.Readiness switch
        {
            Readiness.Ready => HealthStatus.Healthy,
            Readiness.Waiting => HealthStatus.Degraded,
            _ => HealthStatus.Unhealthy
        };
        return Task.FromResult(new HealthCheckResult(status));
    }
}
