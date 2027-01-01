namespace Nagwag.Bench.Checks.Warming;

/// <summary>What one look at the Eye found, each part none when it couldn't be read.</summary>
/// <param name="Camera">The camera chip's warmth in Celsius, which only an open camera tells.</param>
/// <param name="PiCelsius">The Pi chip's.</param>
/// <param name="Pi">What the Pi counted.</param>
internal sealed record WarmingRow(double? Camera, double? PiCelsius, PiCounts? Pi)
{
    /// <summary>Whether one of the two temperatures is missing.</summary>
    public bool IsBlind => Camera is null || PiCelsius is null;

    /// <summary>Whether a number is missing.</summary>
    public bool HasAGap => IsBlind || Pi is null;
}
