namespace Nagwag.Devices.Contract.Lights.Reporting;

/// <summary>
/// One reading as it travels: whether it was taken, and the number when it was. A reading not taken carries no number
/// and never a zero, so whoever reads it can't take a missing reading for a real one.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record MeasurementReply
{
    /// <summary>
    /// A reading as it travels. A number without the flag, the flag without a number, and a number that isn't
    /// finite are all refused.
    /// </summary>
    public MeasurementReply(bool measured, double? value)
    {
        // A number is there exactly when the reading was taken, so neither half can say what the other doesn't.
        if (measured != value.HasValue)
            throw new ArgumentException(null, nameof(Value));

        // A number that isn't finite can't be written into the reply's JSON.
        if (value is { } number && !double.IsFinite(number))
            throw new ArgumentOutOfRangeException(nameof(Value));

        Measured = measured;
        Value = value;
    }

    /// <summary>Whether the reading was taken.</summary>
    public bool Measured { get; }

    /// <summary>The number read; none when the reading wasn't taken.</summary>
    public double? Value { get; }

    /// <summary>A reading as it travels; the reading is asked whether it was taken before its number is.</summary>
    public static MeasurementReply Of(Measurement measurement) =>
        measurement.IsMeasured ? new MeasurementReply(true, measurement.Value) : new MeasurementReply(false, null);
}
