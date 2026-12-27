using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Tests.Health.TimedOut;

namespace Nagwag.Devices.Service.Tests.Control.Presence;

/// <summary>
/// The pretend radar and heat sensor, whose reading a test can make fail, with an error that names no part, as a
/// driver's lost link or its own bug would, or with a part's fault, whose health check it can make fail apart, during
/// whose reading it can change the world, and whose readings and checks it can hang, deaf to their tokens.
/// </summary>
internal sealed class FailingPresence : IPresenceSensor
{
    private readonly PretendPresenceSensor _sensors = new();
    private volatile Exception? _failure;
    private volatile Exception? _checkFailure;
    private volatile Action? _duringRead;
    private int _taken;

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

    /// <summary>
    /// The gate each reading stops at while a test holds it, and how many readings reached the sensors.
    /// </summary>
    public DriverHold Reads { get; } = new();

    /// <summary>The gate each health check stops at while a test holds it.</summary>
    public DriverHold Checks { get; } = new();

    /// <summary>How many readings have taken what the sensors said then, or failed as a test set.</summary>
    public int Taken => Volatile.Read(ref _taken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken)
    {
        await Checks.PassAsync();
        if (_checkFailure is { } failure)
            throw failure;

        return await _sensors.CheckHealthAsync(cancellationToken);
    }

    /// <summary>Runs this while each reading is under way, from now on, as a change the world makes mid-read.</summary>
    public void DuringRead(Action change) => _duringRead = change;

    /// <inheritdoc />
    public async Task<PresenceReading> ReadAsync(CancellationToken cancellationToken)
    {
        await Reads.PassAsync();
        try
        {
            if (_failure is { } failure)
                throw failure;

            _duringRead?.Invoke();
            return await _sensors.ReadAsync(cancellationToken);
        }
        finally
        {
            // Counted only now: a test that waited for the reading to be reached could still change what it reads.
            Interlocked.Increment(ref _taken);
        }
    }
}
