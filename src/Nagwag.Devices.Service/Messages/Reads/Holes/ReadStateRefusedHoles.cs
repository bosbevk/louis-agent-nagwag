namespace Nagwag.Devices.Service.Messages.Reads.Holes;

/// <summary>The address of a resource that may not be read now, and the state the camera is in.</summary>
public sealed record ReadStateRefusedHoles(string Uri, string State);
