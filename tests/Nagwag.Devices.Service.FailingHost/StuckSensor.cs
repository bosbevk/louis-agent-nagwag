using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Service.FailingHost;

/// <summary>
/// A presence sensor that reads as the pretend one does and fails when it is stopped, as a driver does that couldn't
/// leave its hardware stopped.
/// </summary>
public sealed class StuckSensor : IPresenceSensor, IStops
{
    /// <summary>The program's first argument, which has it run this sensor on a board's flow that works.</summary>
    public const string Argument = "stuck-sensor";

    /// <summary>The words the stop fails with, which a test looks for in what the program wrote as it ended.</summary>
    public const string Failure = "the failing host's sensor would not stop on purpose";

    private readonly PretendPresenceSensor _sensor = new();

    /// <summary>As far as the pretend one's radar reaches.</summary>
    public double RadarReachMetres => _sensor.RadarReachMetres;

    /// <summary>What the pretend one reads.</summary>
    public Task<PresenceReading> ReadAsync(CancellationToken cancellationToken) => _sensor.ReadAsync(cancellationToken);

    /// <summary>The pretend one's health.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _sensor.CheckHealthAsync(cancellationToken);

    /// <summary>Always fails.</summary>
    public Task StopAsync(CancellationToken cancellationToken) =>
        Task.FromException(new InvalidOperationException(Failure));
}
