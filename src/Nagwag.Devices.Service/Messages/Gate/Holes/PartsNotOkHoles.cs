namespace Nagwag.Devices.Service.Messages.Gate.Holes;

/// <summary>The tool refused for its parts, and each part that fails it, in words.</summary>
public sealed record PartsNotOkHoles(string Tool, string Parts);
