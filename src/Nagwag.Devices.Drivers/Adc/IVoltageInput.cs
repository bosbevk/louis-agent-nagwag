namespace Nagwag.Devices.Drivers.Adc;

/// <summary>
/// One wire whose voltage can be read, whatever chip reads it: a motor's angle wire, or a switch's. What the volts mean
/// is for whoever asked.
/// </summary>
public interface IVoltageInput
{
    /// <summary>
    /// Reads the wire's volts now without holding up its caller's thread, and throws when it can't, so an unreadable
    /// wire is never a number. The token stops a read that hasn't reached the hardware yet; one that has runs to its
    /// end.
    /// </summary>
    Task<double> ReadVoltsAsync(CancellationToken cancellationToken);
}
