namespace Nagwag.Devices.Drivers.InfraredLights.Hardware;

/// <summary>
/// One reading of the hardware: a finite number, or not measured at all, never a null and never NaN.
/// </summary>
public readonly record struct Measurement
{
    private readonly double _value;

    /// <summary>A reading the hardware took; only a finite number gets here.</summary>
    private Measurement(double value)
    {
        _value = value;
        IsMeasured = true;
    }

    /// <summary>A reading the hardware couldn't take.</summary>
    public static Measurement NotMeasured => default;

    /// <summary>Whether the hardware took this reading.</summary>
    public bool IsMeasured { get; }

    /// <summary>The number read; asking a reading that wasn't taken is a mistake, and throws.</summary>
    public double Value => IsMeasured ? _value : throw new InvalidOperationException();

    /// <summary>A reading the hardware took; a number that isn't finite is refused.</summary>
    public static Measurement Of(double value) =>
        double.IsFinite(value) ? new Measurement(value) : throw new ArgumentOutOfRangeException(nameof(value));

    /// <summary>Whether this reading was taken and is above the limit.</summary>
    public bool IsAbove(double limit) => IsMeasured && _value > limit;

    /// <summary>Whether this reading was taken and is below the limit.</summary>
    public bool IsBelow(double limit) => IsMeasured && _value < limit;
}
