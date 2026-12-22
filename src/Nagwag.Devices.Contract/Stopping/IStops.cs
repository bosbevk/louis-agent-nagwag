namespace Nagwag.Devices.Contract.Stopping;

/// <summary>
/// A driver that runs work of its own, such as a loop watching its hardware, and so must be stopped when the device
/// stops, whether or not it ever proved itself at the start.
/// </summary>
public interface IStops
{
    /// <summary>
    /// Ends the driver's own work, and walks away when the token ends, even from hardware that hangs. A second stop
    /// does nothing more.
    /// </summary>
    Task StopAsync(CancellationToken cancellationToken);
}
