namespace Nagwag.Devices.Drivers.Presence.Hardware.Serial;

/// <summary>
/// One open link to the radar over the board's serial port, read through the port's own stream. Closing it closes
/// the port, which fails a read still waiting.
/// </summary>
/// <remarks>
/// Adapter: the serial port's stream is fitted to the driver's own link, so the reader that runs on the farm never
/// sees the library. The link holds the port as well as its stream, because only the port's own dispose lets the
/// device go.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class SerialRadarConnection(Stream stream, IDisposable port) : IRadarConnection
{
    private int _closed;

    /// <inheritdoc />
    public ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken) =>
        stream.ReadAsync(buffer, cancellationToken);

    /// <summary>Closes the port, once, however often it is asked.</summary>
    public ValueTask DisposeAsync()
    {
        // The reader's stop and its own close after a loss may both ask, on two threads, so only the first disposes.
        if (Interlocked.Exchange(ref _closed, 1) == 0) port.Dispose();
        return ValueTask.CompletedTask;
    }
}
