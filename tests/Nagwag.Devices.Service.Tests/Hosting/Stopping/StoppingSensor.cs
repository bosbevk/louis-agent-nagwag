using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Service.Tests.Hosting.Stopping;

/// <summary>
/// A pretend presence sensor with work of its own to stop, as the real driver has, which never proves itself at the
/// start: it counts its stops, and can hang without ever honouring its token, or throw.
/// </summary>
internal sealed class StoppingSensor : IPresenceSensor, IStops
{
    private readonly PretendPresenceSensor _pretend = new();
    private int _stops;

    /// <summary>How many times it was asked to stop.</summary>
    public int Stops => Volatile.Read(ref _stops);

    /// <summary>Whether its stop hangs, never honouring its token, as a link stuck on its close would.</summary>
    public bool StopHangs { get; init; }

    /// <summary>A failure its stop throws, when the test gives one.</summary>
    public Exception? StopFailure { get; init; }

    /// <summary>Runs as its stop begins, so a test can see what had happened by then.</summary>
    public Action? AtStop { get; init; }

    /// <inheritdoc />
    public double RadarReachMetres => _pretend.RadarReachMetres;

    /// <inheritdoc />
    public Task<PresenceReading> ReadAsync(CancellationToken cancellationToken) =>
        _pretend.ReadAsync(cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _pretend.CheckHealthAsync(cancellationToken);

    /// <summary>Counts the stop, then ends, hangs or throws, as the test says.</summary>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _stops);
        AtStop?.Invoke();

        if (StopFailure is { } failure)
            return Task.FromException(failure);
        return StopHangs ? new TaskCompletionSource().Task : Task.CompletedTask;
    }
}
