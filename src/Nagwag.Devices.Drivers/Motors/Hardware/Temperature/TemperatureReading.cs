namespace Nagwag.Devices.Drivers.Motors.Hardware.Temperature;

/// <summary>What one probe answered: a temperature, or why it has none, and never both.</summary>
public sealed record TemperatureReading
{
    /// <summary>A temperature that was measured; a number that isn't finite is refused.</summary>
    // A NaN is neither warm nor cool, so it would pass every limit unseen.
    public TemperatureReading(double celsius) =>
        Celsius = double.IsFinite(celsius) ? celsius : throw new ArgumentOutOfRangeException(nameof(celsius));

    /// <summary>A temperature that couldn't be had, and why.</summary>
    public TemperatureReading(TemperatureFault fault) => Fault = fault;

    /// <summary>The temperature, or none when there is a fault.</summary>
    public double? Celsius { get; }

    /// <summary>Why there is no temperature, or none when there is one.</summary>
    public TemperatureFault? Fault { get; }
}
