using System.IO.Ports;

namespace Nagwag.Devices.Drivers.Presence.Hardware.Serial;

/// <summary>
/// The radar's serial port on the board, opened at the radar's own speed and framing for each new link. It holds
/// nothing between opens, so every link is a fresh port.
/// </summary>
/// <remarks>
/// Factory, over the serial port library: each open makes and opens a new port and hands back a link that owns it, so
/// a port a failure left half-closed is never reused. The radar's wire is fixed by its maker's serial protocol
/// (LD2410C, V1.07): 256000 baud, eight data bits, no parity, one stop bit and no flow control.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class SerialRadarPort : IRadarSerialPort
{
    private const int BaudRate = 256000;
    private const int DataBits = 8;

    private readonly string _portName;

    /// <summary>The port with this name, such as the board's UART device.</summary>
    public SerialRadarPort(string portName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(portName);
        _portName = portName;
    }

    /// <inheritdoc />
    public Task<IRadarConnection> OpenAsync(CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<IRadarConnection>(cancellationToken);

        var port = new SerialPort(_portName, BaudRate, Parity.None, DataBits, StopBits.One)
        {
            Handshake = Handshake.None
        };
        try
        {
            port.Open();
        }
        catch (Exception failure)
        {
            // A port that failed to open is let go here, and the failure goes to the caller as it is.
            port.Dispose();
            return Task.FromException<IRadarConnection>(failure);
        }

        // The open can't be stopped once begun, so a stop that came during it closes the port it gave.
        if (cancellationToken.IsCancellationRequested)
        {
            port.Dispose();
            return Task.FromCanceled<IRadarConnection>(cancellationToken);
        }

        return Task.FromResult<IRadarConnection>(new SerialRadarConnection(port.BaseStream, port));
    }
}
