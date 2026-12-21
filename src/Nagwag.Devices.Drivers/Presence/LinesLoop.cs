using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.HeatSensor;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Drivers.Presence.Radar;

namespace Nagwag.Devices.Drivers.Presence;

/// <summary>
/// Reads the heat sensor's line and the radar's line once a period until the driver stops it, and hands each read to
/// its part's watch; a line that can't be read leaves only its own part unknown.
/// </summary>
internal sealed class LinesLoop(
    ISensorLine pirLine,
    ISensorLine radarOutLine,
    HeatSensorWatch heat,
    RadarWatch radar,
    PresenceLimits limits,
    IPresenceJournal journal,
    TimeProvider time)
{
    /// <summary>Reads both lines now.</summary>
    public void ReadOnce()
    {
        ReadHeatLine();
        ReadRadarLine();
    }

    /// <summary>
    /// Reads both lines each period until the stop token is cancelled, then ends quietly. Its timer is made before
    /// this first returns, so the first period counts from the call.
    /// </summary>
    public async Task RunAsync(CancellationToken stopping)
    {
        using var timer = new PeriodicTimer(limits.LinesPeriod, time);
        try
        {
            while (await timer.WaitForNextTickAsync(stopping))
                ReadOnce();
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            // The stop ends the wait for the next period, and that is the loop's end.
        }
    }

    /// <summary>Hands the heat sensor's watch one read of its line, or that it couldn't be read.</summary>
    private void ReadHeatLine()
    {
        if (ReadLevel(pirLine) is not { } high)
        {
            heat.ObserveUnreadable();
            return;
        }

        Note(DevicePart.HeatSensor, heat.Observe(high, time.GetTimestamp()));
    }

    /// <summary>Hands the radar's watch one read of its line, or that it couldn't be read.</summary>
    private void ReadRadarLine()
    {
        var level = ReadLevel(radarOutLine);
        var at = time.GetTimestamp();
        var changes = level is { } high ? radar.ObserveOut(high, at) : radar.ObserveOutUnreadable(at);
        Note(DevicePart.Radar, changes);
    }

    /// <summary>Reads the line: high, low, or none when it can't be read.</summary>
    private static bool? ReadLevel(ISensorLine line)
    {
        try
        {
            return line.Read();
        }
        catch (Exception)
        {
            // A line that can't be read is unknown, never low, and the other line is still read.
            return null;
        }
    }

    /// <summary>Sends the journal each change a watch gave for this part.</summary>
    private void Note(DevicePart part, IReadOnlyList<PresenceCause> changes)
    {
        foreach (var cause in changes)
        {
            var note = new PresenceNote(part, cause);
            try
            {
                journal.Write(note);
            }
            catch (Exception)
            {
                // The journal is the program's; whatever it does wrong, the lines are still read.
            }
        }
    }
}
