namespace Nagwag.Devices.Service.Messages.GateLog.Holes;

/// <summary>A tool whose arguments couldn't be read, and why, cleaned for the log.</summary>
public sealed record ArgumentsNotReadHoles(string Tool, string Error);
