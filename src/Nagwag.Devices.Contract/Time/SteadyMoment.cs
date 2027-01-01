namespace Nagwag.Devices.Contract.Time;

/// <summary>
/// One moment on a clock's steady count, which no change of the time of day moves. Only the clock it was made by can
/// say how far off it is, and one that nobody made is long over.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public readonly record struct SteadyMoment
{
    private readonly long _timestamp;

    /// <summary>The moment at this count of a clock.</summary>
    private SteadyMoment(long timestamp) => _timestamp = timestamp;

    /// <summary>The moment this long from now.</summary>
    public static SteadyMoment After(TimeSpan time, TimeProvider clock) => After(time, clock.GetTimestamp(), clock);

    /// <summary>The moment this long after an earlier count of the same clock.</summary>
    public static SteadyMoment After(TimeSpan time, long timestamp, TimeProvider clock)
    {
        // Rounded down, so a moment never comes later than it was asked for.
        var counts = (Int128)time.Ticks * clock.TimestampFrequency / TimeSpan.TicksPerSecond;
        return new SteadyMoment(timestamp + (long)counts);
    }

    /// <summary>The earlier of two moments of one clock.</summary>
    public static SteadyMoment FindEarlier(SteadyMoment one, SteadyMoment other) =>
        one._timestamp <= other._timestamp ? one : other;

    /// <summary>The later of two moments of one clock.</summary>
    public static SteadyMoment FindLater(SteadyMoment one, SteadyMoment other) =>
        one._timestamp >= other._timestamp ? one : other;

    /// <summary>How long it is until this moment, and zero or less once it has come.</summary>
    public TimeSpan FindTimeLeft(TimeProvider clock) => clock.GetElapsedTime(clock.GetTimestamp(), _timestamp);
}
