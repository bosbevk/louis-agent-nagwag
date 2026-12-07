namespace Nagwag.Devices.Service.Messages.GateLog.Holes;

/// <summary>A tool that failed with its part's fault, and the fault's code.</summary>
public sealed record ToolPartFailedHoles(string Tool, string Reason);
