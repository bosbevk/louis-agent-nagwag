namespace Nagwag.Devices.Drivers.Motors.Hardware.Temperature;

/// <summary>The probe on one motor's case, which says how warm that motor is.</summary>
public interface ITemperatureProbe
{
    /// <summary>
    /// Measures the temperature now, or says why it can't. It may hold its caller's thread, and longer than its token
    /// lasts, so whoever calls it gives it a thread to spare and a deadline.
    /// </summary>
    Task<TemperatureReading> ReadAsync(CancellationToken cancellationToken);
}
