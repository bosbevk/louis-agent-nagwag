namespace Nagwag.Devices.Drivers.Motors.Hardware.Temperature;

/// <summary>The probe on one motor's case, which says how warm that motor is.</summary>
public interface ITemperatureProbe
{
    /// <summary>
    /// Measures the temperature now, and may hold its caller's thread longer than its token lasts, so whoever calls it
    /// gives it a thread to spare and a deadline. A probe that can't be read is an answer too, never an exception.
    /// </summary>
    Task<TemperatureReading> ReadAsync(CancellationToken cancellationToken);
}
