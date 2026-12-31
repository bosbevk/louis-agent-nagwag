namespace Nagwag.Devices.Drivers.Camera.Hardware.Feed;

/// <summary>
/// A wait for an open camera's picture was called off after the camera had said how warm it is and before the picture
/// that belongs to it came. It carries that number, which nobody would hear otherwise.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class FeedCalledOffException(double? sensorCelsius, CancellationToken calledOffBy)
    : OperationCanceledException(calledOffBy)
{
    /// <summary>How warm the camera's chip is by the last it said, or none when it said nothing new.</summary>
    public double? SensorCelsius => sensorCelsius;
}
