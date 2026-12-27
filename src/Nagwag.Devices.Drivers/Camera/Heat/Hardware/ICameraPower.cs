namespace Nagwag.Devices.Drivers.Camera.Heat.Hardware;

/// <summary>The switch of the camera's own power, which is only looked at. Nothing here turns it.</summary>
public interface ICameraPower
{
    /// <summary>
    /// Whether the camera has its power now. It may hold its caller's thread longer than its token lasts, so whoever
    /// calls it gives it a thread to spare and a deadline.
    /// </summary>
    Task<CameraPowerStatus> ReadStatusAsync(CancellationToken cancellationToken);
}
