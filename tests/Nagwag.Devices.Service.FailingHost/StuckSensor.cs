using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Service.FailingHost;

/// <summary>
/// A presence sensor that reads as the pretend one does, and that is slow to stop, writes to the service's log as it
/// does and then fails, as a driver does that couldn't leave its hardware stopped. How far its stop came stands in the
/// file it is given.
/// </summary>
public sealed class StuckSensor(IPresenceJournal journal, string signsFile) : IPresenceSensor, IQualifies, IStops
{
    /// <summary>
    /// The program's first argument, which has it run this sensor on a board's flow that works. The file for its signs
    /// is the second.
    /// </summary>
    public const string Argument = "stuck-sensor";

    /// <summary>The words the stop fails with, which a test looks for in what the program wrote as it ended.</summary>
    public const string Failure = "the failing host's sensor would not stop on purpose";

    /// <summary>The first line of its file, there once nothing cut its slow stop short.</summary>
    public const string Waited = "the failing host's sensor took its whole time to stop";

    /// <summary>The next line of its file, there once the line it wrote to the service's log let it go on.</summary>
    public const string Logged = "the failing host's sensor wrote to the log as it stopped";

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

    /// <summary>Has nothing to prove.</summary>
    public Task QualifyAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Takes its time, writes to the service's log as a real driver does, and always fails.</summary>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        // The signs go to a file, never to the console: on Linux .NET has one lock for both its outputs, so with the
        // errors stuck a line to the plain output would wait too.
        await Task.Delay(StopTime, cancellationToken);
        Sign(Waited);

        var lastNote = new PresenceNote(DevicePart.Radar, PresenceCause.RadarLineLost);
        journal.Write(lastNote);
        Sign(Logged);
        throw new InvalidOperationException(Failure);
    }

    /// <summary>Adds a line to its file.</summary>
    private void Sign(string words) => File.AppendAllLines(signsFile, [words]);
}
