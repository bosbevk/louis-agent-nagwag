namespace Nagwag.Devices.Drivers.Camera.Hardware;

/// <summary>
/// The loss of a camera that was kept open: why it ended, and when that ending was over, as a timestamp of the
/// device's own <see cref="TimeProvider"/>.
/// </summary>
public sealed record CameraLoss(CaptureFailedException Failure, long GoneAt);
