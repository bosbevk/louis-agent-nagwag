namespace Nagwag.Devices.Service.Messages.HealthCheck.Holes;

/// <summary>
/// The part a driver's health check reported failed, and the driver's other parts it said nothing of, by wire name.
/// </summary>
public sealed record HealthCheckAnsweredOnlyFaultHoles(string Part, string Siblings);
