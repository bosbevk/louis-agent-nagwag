namespace Nagwag.Devices.Drivers.Board.Heat.Hardware;

/// <summary>The thermometer in the Pi's own chip, which says how warm that chip is and nothing of the room.</summary>
public interface IPiThermometer
{
    /// <summary>
    /// The chip's temperature now in °C, just as it was given, or none when it can't be read. It may hold its caller's
    /// thread longer than its token lasts, so whoever calls it gives it a thread to spare and a deadline.
    /// </summary>
    Task<double?> ReadCelsiusAsync(CancellationToken cancellationToken);
}
