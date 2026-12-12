namespace Nagwag.Devices.Contract.Lights.Reporting;

/// <summary>
/// What the lights' reading answers on the wire: the current they draw and the board's temperature, each taken
/// or not, and the UTC moment they were read.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record LightsReply(MeasurementReply CurrentAmps, MeasurementReply BoardCelsius, DateTimeOffset ReadAtUtc)
{
    /// <summary>A sample as it travels.</summary>
    public static LightsReply Of(LightsSample sample) =>
        new(
            MeasurementReply.Of(sample.Reading.CurrentAmps),
            MeasurementReply.Of(sample.Reading.BoardCelsius),
            sample.ReadAtUtc);
}
