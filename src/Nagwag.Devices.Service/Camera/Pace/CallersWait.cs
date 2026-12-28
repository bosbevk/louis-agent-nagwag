namespace Nagwag.Devices.Service.Camera.Pace;

/// <summary>
/// Why a slowed camera gives a caller no picture just now: how long is left, and the pace that holds for callers.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record CallersWait(TimeSpan Left, TimeSpan Pace)
{
    /// <summary>The time left in whole seconds, rounded up, so whoever waits that long never comes too early.</summary>
    public int SecondsLeft => (int)Math.Ceiling(Left.TotalSeconds);

    /// <summary>The pace in seconds.</summary>
    public int PaceInSeconds => (int)Pace.TotalSeconds;
}
