namespace Nagwag.Packs.Watch.Telling;

/// <summary>A sensor's stock of lines and the earliest it may have another.</summary>
internal sealed class SensorBucket(LineLimits limits)
{
    private int _used;
    private TimeSpan _lastNoticed;
    private TimeSpan _nextLine;

    /// <summary>How many lines the sensor has now, including the ones it earned while nothing moved.</summary>
    public int InHand(TimeSpan now) => limits.Stock - Used(now);

    /// <summary>How many spent lines the sensor has yet to earn back.</summary>
    private int Used(TimeSpan now)
    {
        long earned = (now - _lastNoticed).Ticks / limits.Refill.Ticks;
        return (int)Math.Max(0, _used - earned);
    }

    /// <summary>Starts the wait for a refill again, even when no line comes.</summary>
    public void Notice(TimeSpan now)
    {
        _used = Used(now);
        _lastNoticed = now;
    }

    /// <summary>Uses a line for a sighting just noticed, if there is one to spare and enough time has passed.</summary>
    public bool TryTake(TimeSpan now)
    {
        if (_used == limits.Stock || now < _nextLine) return false;
        _used++;
        Named(now);
        return true;
    }

    /// <summary>A line named this sensor, even if the other paid for it.</summary>
    public void Named(TimeSpan now) => _nextLine = now + limits.LineGap;
}
