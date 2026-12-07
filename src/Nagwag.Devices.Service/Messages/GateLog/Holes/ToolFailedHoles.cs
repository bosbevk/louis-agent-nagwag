namespace Nagwag.Devices.Service.Messages.GateLog.Holes;

/// <summary>A tool that failed with no part at fault, and its error, cleaned for the log.</summary>
public sealed record ToolFailedHoles(string Tool, string Error);
