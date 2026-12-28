using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Service.Tests.Hosting.Stopping;

/// <summary>
/// A pretend presence sensor with work of its own to stop that must prove itself at the start, as the real driver must,
/// and whose qualification never ends nor honours its token, so the start walks away from it, or breaks when the test
/// says so; it counts its stops.
/// </summary>
internal sealed class HeldSensor : IPresenceSensor, IStops, IQualifies
{
    private readonly PretendPresenceSensor _pretend = new();

    private readonly TaskCompletionSource _qualificationBegan =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private int _stops;

    /// <summary>How many times it was asked to stop.</summary>
    public int Stops => Volatile.Read(ref _stops);

    /// <summary>
    /// Ends once the sensor was asked to qualify, so a test moves the clock only after the start's attempt began.
    /// </summary>
    public Task QualificationBegan => _qualificationBegan.Task;

    /// <summary>What the next health check says of this health's part, ok until a test sets it.</summary>
    public void Answer(PartHealth health) => _pretend.Answer(health);

    /// <inheritdoc />
    public double RadarReachMetres => _pretend.RadarReachMetres;

    /// <inheritdoc />
    public Task<PresenceReading> ReadAsync(CancellationToken cancellationToken) =>
        _pretend.ReadAsync(cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _pretend.CheckHealthAsync(cancellationToken);

    /// <summary>What the qualification breaks with, in place of never ending, when the test gives one.</summary>
    public Exception? BreaksWith { get; init; }

    /// <summary>Says it began, then breaks, or never ends, as a driver stuck on its first read would.</summary>
    public Task QualifyAsync(CancellationToken cancellationToken)
    {
        _qualificationBegan.TrySetResult();
        return BreaksWith is { } broke ? Task.FromException(broke) : new TaskCompletionSource().Task;
    }

    /// <summary>Counts the stop, and ends.</summary>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _stops);
        return Task.CompletedTask;
    }
}
