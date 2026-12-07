namespace Nagwag.Devices.Service.Messages.HealthCheck.Holes;

/// <summary>The parts whose driver's health check failed, and why, cleaned for the log.</summary>
public sealed record HealthCheckFailedHoles(string Parts, string Error);
