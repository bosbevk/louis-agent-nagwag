namespace Nagwag.Devices.Service.Messages.Control.Holes;

/// <summary>
/// Why the event flow's connection was lost, cleaned for the log, and the first and longest waits before it is tried
/// again.
/// </summary>
public sealed record EventFlowLostHoles(string Error, TimeSpan First, TimeSpan Longest);
