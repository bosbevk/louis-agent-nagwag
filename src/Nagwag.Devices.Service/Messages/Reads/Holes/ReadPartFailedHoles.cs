namespace Nagwag.Devices.Service.Messages.Reads.Holes;

/// <summary>A read that failed with its part's fault, and the fault's code.</summary>
public sealed record ReadPartFailedHoles(string Uri, string Reason);
