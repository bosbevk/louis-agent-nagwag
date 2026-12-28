using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Contract.Health.Reporting.Temperatures;

/// <summary>
/// One temperature as it travels: a number in °C with the time it was read, or the reason there is none. A missing one
/// is never a zero, and never an old number.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record TemperatureReply
{
    /// <summary>
    /// A temperature as it travels. A number has its time and no reason, and a missing one its reason and no time;
    /// anything in between is refused, and so is a number that thermometer can't give, and a thermometer or a reason
    /// that isn't one of the contract's.
    /// </summary>
    public TemperatureReply(Thermometer of, MeasurementReply celsius, DateTimeOffset? readAtUtc,
        MissingTemperature? missing, LimitsReply? limits)
    {
        // A thermometer and a reason each travel by a name of their own, so a number that is neither is refused.
        if (!Enum.IsDefined(of))
            throw new ArgumentException(null, nameof(of));
        if (missing is { } reason && !Enum.IsDefined(reason))
            throw new ArgumentException(null, nameof(missing));

        // A number this chip can't have comes from something broken, so it is told to nobody.
        if (celsius.Value is { } number && !ThermometerRange.Includes(of, number))
            throw new ArgumentException(null, nameof(celsius));

        // A number stands with its time, and a reason only where there is no number.
        if (celsius.Measured != readAtUtc.HasValue)
            throw new ArgumentException(null, nameof(readAtUtc));
        if (celsius.Measured == missing.HasValue)
            throw new ArgumentException(null, nameof(missing));

        Of = of;
        Celsius = celsius;
        ReadAtUtc = readAtUtc;
        Missing = missing;
        Limits = limits;
    }

    /// <summary>What this is the temperature of.</summary>
    public Thermometer Of { get; }

    /// <summary>The number in °C, just as it was read, when there is one.</summary>
    public MeasurementReply Celsius { get; }

    /// <summary>When the number was read, by the Eye's time of day as it answered; none without a number.</summary>
    [JsonConverter(typeof(UtcTimeConverter))]
    public DateTimeOffset? ReadAtUtc { get; }

    /// <summary>Why there is no number; none when there is one.</summary>
    public MissingTemperature? Missing { get; }

    /// <summary>
    /// The limits the Eye goes by for this chip, with or without a number; none on an Eye that doesn't watch its
    /// camera's heat.
    /// </summary>
    public LimitsReply? Limits { get; }
}
