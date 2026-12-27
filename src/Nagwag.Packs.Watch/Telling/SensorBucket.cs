namespace Nagwag.Packs.Watch.Telling;

/// <summary>A sensor's stock of lines and the earliest it may have another.</summary>
internal sealed class SensorBucket(LineLimits limits)
{
    private int _stock = limits.Stock;
    private TimeSpan _lastNoticed;
    private TimeSpan _nextLine;

    /// <summary>How many lines the sensor has now, including the ones it earned while nothing moved.</summary>
    public int InHand(TimeSpan now)
    {
        long earned = (now - _lastNoticed).Ticks / limits.Refill.Ticks;
        return (int)Math.Min(limits.Stock, _stock + earned);
    }

    /// <summary>Starts the wait for a refill again, even when no line comes.</summary>
    public void Notice(TimeSpan now)
    {
        _stock = InHand(now);
        _lastNoticed = now;
    }

    /// <summary>Uses a line for a sighting just noticed, if there is one to spare and enough time has passed.</summary>
    public bool TryTake(TimeSpan now)
    {
        if (_stock == 0 || now < _nextLine) return false;
        _stock--;
        Named(now);
        return true;
    }

    /// <summary>A line named this sensor, even if the other paid for it.</summary>
    public void Named(TimeSpan now) => _nextLine = now + limits.LineGap;
}
