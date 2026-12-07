using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Thermal;
using Nagwag.Devices.Emulators.Health;

namespace Nagwag.Devices.Emulators.Thermal;

/// <summary>
/// A thermal sensor with no hardware behind it. It finds nothing warm until a test says which hotspots it sees, then
/// answers those, as they were when the test said so. Its health is ok until a test sets a failure.
/// </summary>
/// <remarks>
/// Fowler's fake: a working object that takes a shortcut, here a list kept in memory instead of a sensor's grid. It
/// keeps the same contract as the real sensor's driver, so the tool and its tests are proved before any hardware
/// exists.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendThermalSensor : IThermalSensor
{
    private readonly Lock _gate = new();
    private readonly PretendHealth _health = new(DevicePart.ThermalSensor);
    private IReadOnlyList<Hotspot> _hotspots = [];

    /// <summary>Makes the sensor see these hotspots from now on, kept as a copy of the list given.</summary>
    public void Sense(IReadOnlyList<Hotspot> hotspots)
    {
        // A copy of its own, read-only, so neither the test's list nor a caller's cast can change what it answers.
        var seen = Array.AsReadOnly(hotspots.ToArray());

        lock (_gate)
            _hotspots = seen;
    }

    /// <summary>Makes the sensor answer this health from now on.</summary>
    public void Answer(PartHealth health) => _health.Answer(health);

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _health.CheckAsync(cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<Hotspot>> FindHotspotsAsync(CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<IReadOnlyList<Hotspot>>(cancellationToken);

        // A sensor a test failed finds nothing: the search fails as a real driver's does, naming the sensor.
        if (_health.FaultOf(DevicePart.ThermalSensor) is { } fault)
            return Task.FromException<IReadOnlyList<Hotspot>>(fault);

        lock (_gate)
            return Task.FromResult(_hotspots);
    }
}
