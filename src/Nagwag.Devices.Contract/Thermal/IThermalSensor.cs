using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Thermal;

/// <summary>
/// The thermal sensor that finds warm places on its grid: the pretend one, and later the real one's driver.
/// </summary>
public interface IThermalSensor : IReportsHealth
{
    /// <summary>Finds the warm places it sees now, each on the sensor's grid; none when nothing is warm.</summary>
    Task<IReadOnlyList<Hotspot>> FindHotspotsAsync(CancellationToken cancellationToken);
}
