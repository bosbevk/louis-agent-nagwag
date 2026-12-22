using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Service.Tests.Hosting.Fitting;

/// <summary>
/// A pretend presence sensor shaped like the real driver, which proves itself, stops and is let go, and counts how
/// many times it was let go, so a test can see who disposes it.
/// </summary>
internal sealed class CountedPresence : IPresenceSensor, IQualifies, IStops, IAsyncDisposable
{
    private readonly PretendPresenceSensor _pretend = new();
    private int _disposals;

    /// <summary>How many times it was let go.</summary>
    public int Disposals => Volatile.Read(ref _disposals);

    /// <inheritdoc />
    public double RadarReachMetres => _pretend.RadarReachMetres;

    /// <inheritdoc />
    public Task<PresenceReading> ReadAsync(CancellationToken cancellationToken) =>
        _pretend.ReadAsync(cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _pretend.CheckHealthAsync(cancellationToken);

    /// <summary>Proves itself at once.</summary>
    public Task QualifyAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Stops at once, with no work of its own to end.</summary>
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Counts being let go.</summary>
    public ValueTask DisposeAsync()
    {
        Interlocked.Increment(ref _disposals);
        return ValueTask.CompletedTask;
    }
}
