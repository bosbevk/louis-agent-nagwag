namespace Nagwag.Devices.Contract.Camera.Pictures.Reported;

/// <summary>
/// What the camera says of the light of one picture: how long it was exposed and by how much the sensor's signal was
/// raised. Each is empty when the camera didn't say.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record LightReading
{
    /// <summary>A reading. A time or a gain that is negative is refused, and so is a gain that isn't finite.</summary>
    public LightReading(TimeSpan? exposureTime, double? gain)
    {
        if (exposureTime < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(ExposureTime));
        if (gain is { } raised && (!double.IsFinite(raised) || raised < 0))
            throw new ArgumentOutOfRangeException(nameof(Gain));

        ExposureTime = exposureTime;
        Gain = gain;
    }

    /// <summary>The reading of a camera that said nothing of the light.</summary>
    public static LightReading NotSaid { get; } = new(null, null);

    /// <summary>How long the picture was exposed.</summary>
    public TimeSpan? ExposureTime { get; }

    /// <summary>How many times the sensor's signal was raised, 1 being not at all.</summary>
    public double? Gain { get; }
}
