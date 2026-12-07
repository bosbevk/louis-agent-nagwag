namespace Nagwag.Devices.Service.Messages.GateLog.Holes;

/// <summary>A tool the gate failed to decide on, and the error, cleaned for the log.</summary>
public sealed record AdmissionFailedHoles(string Tool, string Error);
