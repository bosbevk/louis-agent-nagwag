namespace Nagwag.Devices.Contract.Health.Reporting.Temperatures;

/// <summary>
/// The three limits in °C that the Eye goes by for one chip, as they travel beside its temperature. They only tell:
/// whoever changes one here changes nothing in the Eye.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record LimitsReply
{
    /// <summary>
    /// The limits of one chip. It must be cool under a lower number than it is too warm from, and stop from a higher
    /// one, or they are refused.
    /// </summary>
    public LimitsReply(double warmFrom, double stopFrom, double coolUnder)
    {
        // Asked this way round, so one that is no number at all is refused too.
        if (!(coolUnder < warmFrom && warmFrom < stopFrom)) throw new ArgumentException(null, nameof(warmFrom));

        WarmFrom = warmFrom;
        StopFrom = stopFrom;
        CoolUnder = coolUnder;
    }

    /// <summary>From here on the chip is too warm, and photos come more slowly.</summary>
    public double WarmFrom { get; }

    /// <summary>From here on it is too hot, and there are no photos.</summary>
    public double StopFrom { get; }

    /// <summary>Under this it is cool enough again.</summary>
    public double CoolUnder { get; }
}
