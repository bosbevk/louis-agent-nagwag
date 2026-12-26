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
    private int _checks;
    private int _reads;

    /// <summary>How many times they were read.</summary>
    public int Reads => Volatile.Read(ref _reads);

    /// <summary>How many of their health checks have ended.</summary>
    public int Checks => Volatile.Read(ref _checks);

    /// <summary>
    /// How long each health check takes by the computer's own clock, as on a busy machine. It is no time at first.
    /// </summary>
    public TimeSpan CheckTakes { get; set; }

    /// <inheritdoc />
    public double RadarReachMetres => _pretend.RadarReachMetres;

    /// <summary>Makes the sensors read this from now on.</summary>
    public void Sense(PresenceReading reading) => _pretend.Sense(reading);

    /// <summary>Makes the radar or the heat sensor answer this health from now on.</summary>
    public void Answer(PartHealth health) => _pretend.Answer(health);

    /// <inheritdoc />
    public async Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken)
    {
        // Held whatever the Eye's own deadline says, since a busy machine doesn't let a call go early either.
        await Task.Delay(CheckTakes, CancellationToken.None).ConfigureAwait(false);
        var answers = await _pretend.CheckHealthAsync(cancellationToken).ConfigureAwait(false);
        Interlocked.Increment(ref _checks);
        return answers;
    }

    /// <inheritdoc />
    public Task<PresenceReading> ReadAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _reads);
        return _pretend.ReadAsync(cancellationToken);
    }
}
