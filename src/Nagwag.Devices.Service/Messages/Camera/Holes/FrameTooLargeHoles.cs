namespace Nagwag.Devices.Service.Messages.Camera.Holes;

/// <summary>A picture refused for its size: its bytes, and the most the camera keeps in all.</summary>
public sealed record FrameTooLargeHoles(long Bytes, long MaxBytes);
