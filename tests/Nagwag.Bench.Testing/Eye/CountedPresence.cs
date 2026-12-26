using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Bench.Testing.Eye;

/// <summary>
/// The pretend radar and heat sensor, counting how often they are read, so a test that moves the Eye's clock can wait
/// until the Eye has kept up.
/// </summary>
public sealed class CountedPresence : IPresenceSensor
{
    private readonly PretendPresenceSensor _pretend = new();
    private int _reads;

    /// <summary>How many times they were read.</summary>
    public int Reads => Volatile.Read(ref _reads);

    /// <inheritdoc />
    public double RadarReachMetres => _pretend.RadarReachMetres;

    /// <summary>Makes the sensors read this from now on.</summary>
    public void Sense(PresenceReading reading) => _pretend.Sense(reading);

    /// <summary>Makes the radar or the heat sensor answer this health from now on.</summary>
    public void Answer(PartHealth health) => _pretend.Answer(health);

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _pretend.CheckHealthAsync(cancellationToken);

    /// <inheritdoc />
    public Task<PresenceReading> ReadAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _reads);
        return _pretend.ReadAsync(cancellationToken);
    }
}
