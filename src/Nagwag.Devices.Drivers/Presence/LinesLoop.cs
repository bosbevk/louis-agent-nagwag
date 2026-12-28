using System.Collections.Concurrent;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.HeatSensor;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Drivers.Presence.Radar;

namespace Nagwag.Devices.Drivers.Presence;

/// <summary>
/// Reads the heat sensor's line and the radar's line once a period until the driver stops it, and hands each read to
/// its part's watch; a line that can't be read, or hangs, leaves only its own part unknown.
/// </summary>
/// <remarks>
/// Bulkhead: each line has a loop and a thread of its own, as a ship has walls between its holds. With one loop for
/// both, a read that hangs would leave the other sensor unread too, and that one still works.
/// </remarks>
internal sealed class LinesLoop(
    ISensorLine pirLine,
    ISensorLine radarOutLine,
    HeatSensorWatch heat,
    RadarWatch radar,
    PresenceLimits limits,
    IPresenceJournal journal,
    TimeProvider time)
{
    // When each line's failed read was last noted, by its cause. Both loops write here, each only its own line's cause.
    private readonly ConcurrentDictionary<PresenceCause, long> _unreadableNotedAt = [];

    // Whoever waits for these goes on elsewhere, never on the thread that must read the line again.
    private readonly TaskCompletionSource _heatLineRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _radarLineRead = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Ends once each line's first read has come back, well or not.</summary>
    public Task FirstReads => Task.WhenAll(_heatLineRead.Task, _radarLineRead.Task);

    /// <summary>
    /// Reads each line at once and then each period, until the stop token is cancelled and both reads under way have
    /// come back. It returns at once itself, even beside a line that hangs.
    /// </summary>
    public Task RunAsync(CancellationToken stopping) =>
        Task.WhenAll(
            Task.Run(() => KeepReadingAsync(ReadHeatLine, _heatLineRead, stopping), CancellationToken.None),
            Task.Run(() => KeepReadingAsync(ReadRadarLine, _radarLineRead, stopping), CancellationToken.None));

    /// <summary>Reads one line now and then each period, until the stop token is cancelled, and ends quietly.</summary>
    private async Task KeepReadingAsync(Action read, TaskCompletionSource firstRead, CancellationToken stopping)
    {
        // The timer comes first, so a period counts from the start and not from a slow first read.
        using var timer = new PeriodicTimer(limits.LinesPeriod, time);
        try
        {
            do
            {
                // A loop that gets its thread only after the stop reads nothing.
                stopping.ThrowIfCancellationRequested();
                read();
                firstRead.TrySetResult();
            } while (await timer.WaitForNextTickAsync(stopping));
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            // The stop ends the wait for the next period, and that is the loop's end.
        }
    }

    /// <summary>Hands the heat sensor's watch one read of its line, or that it couldn't be read.</summary>
    public void ReadHeatLine()
    {
        if (!TryRead(pirLine, out var high, out var failure))
        {
            Note(DevicePart.HeatSensor, heat.ObserveUnreadable(), failure);
            return;
        }

        Note(DevicePart.HeatSensor, heat.Observe(high, time.GetTimestamp()));
    }

    /// <summary>Hands the radar's watch one read of its line, or that it couldn't be read.</summary>
    public void ReadRadarLine()
    {
        // Said before the read, so the watch knows of one that never comes back.
        radar.BeginOutRead(time.GetTimestamp());
        var readable = TryRead(radarOutLine, out var high, out var failure);
        var at = time.GetTimestamp();
        var changes = readable ? radar.ObserveOut(high, at) : radar.ObserveOutUnreadable(at);
        Note(DevicePart.Radar, changes, failure);
    }

    /// <summary>Reads the line, or gives back why it couldn't be read.</summary>
    private static bool TryRead(ISensorLine line, out bool high, out Exception? failure)
    {
        try
        {
            high = line.Read();
            failure = null;
            return true;
        }
        catch (Exception caught)
        {
            // A line that can't be read is unknown, never low, and the other line is still read.
            high = false;
            failure = caught;
            return false;
        }
    }

    /// <summary>
    /// Sends the journal each change a watch gave for this part, the note that its line couldn't be read carrying the
    /// failed read's failure and left out while the same line's last one is fresh.
    /// </summary>
    private void Note(DevicePart part, IReadOnlyList<PresenceCause> changes, Exception? failure = null)
    {
        foreach (var cause in changes)
        {
            var isUnreadable = IsLineUnreadable(cause);
            if (isUnreadable && !TryStartTheGap(cause)) continue;

            var note = new PresenceNote(part, cause, isUnreadable ? failure : null);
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

    /// <summary>
    /// Whether this line's failed read may be noted now, which starts its gap again; not while the last gap runs.
    /// </summary>
    private bool TryStartTheGap(PresenceCause cause)
    {
        var now = time.GetTimestamp();
        if (_unreadableNotedAt.TryGetValue(cause, out var notedAt)
            && time.GetElapsedTime(notedAt, now) < limits.UnreadableNoteGap)
            return false;

        _unreadableNotedAt[cause] = now;
        return true;
    }

    /// <summary>Whether the cause is a line that couldn't be read, whose note the read's failure explains.</summary>
    private static bool IsLineUnreadable(PresenceCause cause) =>
        cause is PresenceCause.HeatSensorLineUnreadable or PresenceCause.RadarLineUnreadable;
}
