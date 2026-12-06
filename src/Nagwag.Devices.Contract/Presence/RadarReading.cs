namespace Nagwag.Devices.Contract.Presence;

/// <summary>Whether the radar saw something move, and how far away it is in metres.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record RadarReading
{
    /// <summary>A reading of the radar. A distance that isn't a number, is endless or is negative is refused.</summary>
    public RadarReading(bool detected, double metres)
    {
        // A distance that isn't a finite number can't be written into the reading's JSON.
        if (!double.IsFinite(metres))
            throw new ArgumentOutOfRangeException(nameof(Metres));

        ArgumentOutOfRangeException.ThrowIfNegative(metres, nameof(Metres));

        Detected = detected;
        Metres = metres;
    }

    /// <summary>Whether the radar saw something.</summary>
    public bool Detected { get; }

    /// <summary>How far away it is, in metres; 0 is right at the sensor.</summary>
    public double Metres { get; }
}
