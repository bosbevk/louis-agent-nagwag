using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Service.Tests.Control.Presence;

/// <summary>
/// The pretend radar and heat sensor, whose reading a test can make fail, with an error that names no part, as a
/// driver's lost link or its own bug would, or with a part's fault, and whose health check it can make fail apart.
/// </summary>
internal sealed class FailingPresence : IPresenceSensor
{
    private readonly PretendPresenceSensor _sensors = new();
    private volatile Exception? _failure;
    private volatile Exception? _checkFailure;

    /// <inheritdoc />
    public double RadarReachMetres => _sensors.RadarReachMetres;

    /// <summary>Makes the sensors read this from now on, once they read at all.</summary>
    public void Sense(PresenceReading reading) => _sensors.Sense(reading);

    /// <summary>Makes the radar or the heat sensor answer this health from now on.</summary>
    public void Answer(PartHealth health) => _sensors.Answer(health);

    /// <summary>Makes every reading fail with this from now on.</summary>
    public void FailWith(Exception failure) => _failure = failure;

    /// <summary>Lets the readings through again.</summary>
    public void StopFailing() => _failure = null;

    /// <summary>Makes every health check fail with this from now on, while the readings go on.</summary>
    public void FailChecksWith(Exception failure) => _checkFailure = failure;

    /// <summary>Lets the health checks answer again.</summary>
    public void StopFailingChecks() => _checkFailure = null;

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _checkFailure is { } failure
            ? Task.FromException<IReadOnlyList<PartHealth>>(failure)
            : _sensors.CheckHealthAsync(cancellationToken);

    /// <inheritdoc />
    public Task<PresenceReading> ReadAsync(CancellationToken cancellationToken) =>
        _failure is { } failure
            ? Task.FromException<PresenceReading>(failure)
            : _sensors.ReadAsync(cancellationToken);
}
