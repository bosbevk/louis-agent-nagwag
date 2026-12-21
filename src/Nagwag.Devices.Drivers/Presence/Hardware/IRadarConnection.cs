namespace Nagwag.Devices.Drivers.Presence.Hardware;

/// <summary>
/// One open link to the radar's serial port, read as the bytes come. Disposing it closes the port, may end a read
/// still waiting by failing it, and may be asked more than once.
/// </summary>
public interface IRadarConnection : IAsyncDisposable
{
    /// <summary>
    /// Reads the bytes that have come into the buffer, and gives how many; none means the far end closed the link.
    /// </summary>
    ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken);
}
