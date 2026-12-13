namespace Nagwag.Devices.Service.Messages.Reads.Holes;

/// <summary>A read that failed with no part at fault, and its error, cleaned for the log.</summary>
public sealed record ReadFailedHoles(string Uri, string Error);
