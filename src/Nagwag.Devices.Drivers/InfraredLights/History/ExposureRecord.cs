namespace Nagwag.Devices.Drivers.InfraredLights.History;

/// <summary>
/// How hard the LEDs' rating has been pushed: how many times the board went above it, the hottest it read, and the
/// running time it spent there. It tells whoever looks after the lights, and never trips or locks them out.
/// </summary>
/// <param name="Count">How many times the board went above the rating.</param>
/// <param name="PeakCelsius">The hottest reading above the rating, if there was one.</param>
/// <param name="TimeAbove">The running time the board spent above the rating.</param>
public sealed record ExposureRecord(int Count, double? PeakCelsius, TimeSpan TimeAbove)
{
    /// <summary>No exposure yet.</summary>
    public static ExposureRecord None { get; } = new(0, PeakCelsius: null, TimeSpan.Zero);

    /// <summary>One more exposure, beginning with this reading.</summary>
    public ExposureRecord Begun(double celsius) => new(Count + 1, Hottest(celsius), TimeAbove);

    /// <summary>The exposure going on: this reading, and the running time since the last one above.</summary>
    public ExposureRecord Continued(double celsius, TimeSpan sinceLast) =>
        this with { PeakCelsius = Hottest(celsius), TimeAbove = TimeAbove + sinceLast };

    /// <summary>The peak, raised to this reading if it is hotter; it never falls.</summary>
    private double Hottest(double celsius) => PeakCelsius is { } peak ? Math.Max(peak, celsius) : celsius;
}
