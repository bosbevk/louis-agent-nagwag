namespace Nagwag.Devices.Contract.Presence;

/// <summary>Whether the radar saw something move, and how far away it is in metres.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record RadarReading
{
    /// <summary>A reading of the radar. A negative distance is refused.</summary>
    public RadarReading(bool detected, double metres)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(metres, nameof(Metres));

        Detected = detected;
        Metres = metres;
    }

    /// <summary>Whether the radar saw something.</summary>
    public bool Detected { get; }

    /// <summary>How far away it is, in metres; 0 is right at the sensor.</summary>
    public double Metres { get; }
}
