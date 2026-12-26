using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Service.FailingHost;

/// <summary>
/// A presence sensor that reads as the pretend one does, and that is slow to stop and then fails, as a driver does that
/// couldn't leave its hardware stopped.
/// </summary>
public sealed class StuckSensor : IPresenceSensor, IStops
{
    /// <summary>The program's first argument, which has it run this sensor on a board's flow that works.</summary>
    public const string Argument = "stuck-sensor";

    /// <summary>The words the stop fails with, which a test looks for in what the program wrote as it ended.</summary>
    public const string Failure = "the failing host's sensor would not stop on purpose";

    /// <summary>
    /// The words it writes to the plain output once its stop has run to its end, which a test looks for to see that
    /// nothing cut the stop short.
    /// </summary>
    public const string Stopped = "the failing host's sensor took its whole stop";

    /// <summary>
    /// How long its stop takes: twice what a failed run gives its last words, so an end counted from before the stop
    /// would come first.
    /// </summary>
    private static readonly TimeSpan StopTime = TimeSpan.FromSeconds(4);

    private readonly PretendPresenceSensor _sensor = new();

    /// <summary>As far as the pretend one's radar reaches.</summary>
    public double RadarReachMetres => _sensor.RadarReachMetres;

    /// <summary>What the pretend one reads.</summary>
    public Task<PresenceReading> ReadAsync(CancellationToken cancellationToken) => _sensor.ReadAsync(cancellationToken);

    /// <summary>The pretend one's health.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _sensor.CheckHealthAsync(cancellationToken);

    /// <summary>Takes its time, says that it ran to its end, and always fails.</summary>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(StopTime, cancellationToken);
        Console.Out.WriteLine(Stopped);
        throw new InvalidOperationException(Failure);
    }
}
