namespace Nagwag.Devices.Contract.Presence;

/// <summary>
/// Whether the radar saw something move, and how far away it is in metres; no distance when it senses someone but
/// nothing measured how far.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record RadarReading
{
    /// <summary>
    /// A reading of the radar. A distance that isn't a number, is endless or is negative is refused, and so is no
    /// distance for nobody there.
    /// </summary>
    public RadarReading(bool detected, double? metres)
    {
        // Only someone sensed can lack a distance: nobody there is always at 0 metres.
        if (metres is null && !detected)
            throw new ArgumentException(null, nameof(Metres));

        // A distance that isn't a finite number can't be written into the reading's JSON.
        if (metres is { } measured && !double.IsFinite(measured))
            throw new ArgumentOutOfRangeException(nameof(Metres));

        if (metres < 0)
            throw new ArgumentOutOfRangeException(nameof(Metres));

        Detected = detected;
        Metres = metres;
    }

    /// <summary>Whether the radar saw something.</summary>
    public bool Detected { get; }

    /// <summary>How far away it is, in metres; 0 is right at the sensor, and none means nobody measured it.</summary>
    public double? Metres { get; }
}
