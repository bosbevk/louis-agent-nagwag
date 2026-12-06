namespace Nagwag.Devices.Service.Messages.Camera.Holes;

/// <summary>A read that found no picture: the address as the caller sent it.</summary>
public sealed record FrameNotFoundHoles(string Uri);
