namespace Nagwag.Devices.Drivers.Presence.HeatSensor;

/// <summary>
/// Counts the heat sensor's faults inside a window of time, and says when enough of them fall inside it to lock the
/// sensor out. It keeps them in memory only, so a restart forgets them.
/// </summary>
internal sealed class FaultWindow(TimeSpan window, int toLatch, TimeProvider time)
{
    private readonly Queue<long> _faults = new();

    /// <summary>Whether enough faults fall inside the window to lock the sensor out.</summary>
    public bool IsFull => _faults.Count >= toLatch;

    /// <summary>Counts a fault that started at this timestamp, forgetting those the window has left behind.</summary>
    public void Add(long at)
    {
        // A fault counts while it is younger than the window, so one exactly a window old has left it. The timestamps
        // are the monotonic counter's, which a change to the wall clock can't move.
        while (_faults.TryPeek(out var oldest) && time.GetElapsedTime(oldest, at) >= window)
            _faults.Dequeue();

        _faults.Enqueue(at);
    }
}
