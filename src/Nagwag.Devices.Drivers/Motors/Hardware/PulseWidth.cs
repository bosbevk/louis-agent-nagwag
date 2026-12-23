namespace Nagwag.Devices.Drivers.Motors.Hardware;

/// <summary>
/// How long one pulse to a motor lasts, which is what tells the motor where to stand. One the motors don't understand
/// can't be made.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PulseWidth
{
    private const double ShortestMicroseconds = 500;
    private const double LongestMicroseconds = 2500;

    /// <summary>A pulse of this many microseconds, or a refusal when no motor takes one.</summary>
    public PulseWidth(double microseconds)
    {
        if (!IsPossible(microseconds)) throw new ArgumentOutOfRangeException(nameof(microseconds));

        Microseconds = microseconds;
    }

    /// <summary>The pulse's length in microseconds.</summary>
    public double Microseconds { get; }

    /// <summary>Whether the motors take a pulse this many microseconds long, the ends of their range counted.</summary>
    public static bool IsPossible(double microseconds) =>
        microseconds is >= ShortestMicroseconds and <= LongestMicroseconds;
}
