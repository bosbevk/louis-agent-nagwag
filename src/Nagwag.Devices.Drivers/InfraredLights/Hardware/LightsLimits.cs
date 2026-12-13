namespace Nagwag.Devices.Drivers.InfraredLights.Hardware;

/// <summary>
/// The limits of the fitted LED and its driver, stated by the hardware that has them, so the service never picks them:
/// the current and heat trips, the clearing temperature and hold, how many trips in a window of running time lock the
/// lights out, the LED's rated temperature, and how often and how quickly the hardware must answer.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record LightsLimits
{
    /// <summary>Limits that hold together, or a refusal naming the one that doesn't.</summary>
    public LightsLimits(double currentLimitAmps, double darkCurrentAmps, double heatTripCelsius,
        double clearingCelsius, TimeSpan clearingHold, int tripsToLockout, TimeSpan tripWindow,
        double ledRatingCelsius, TimeSpan samplingPeriod, TimeSpan readDeadline, TimeSpan switchDeadline,
        TimeSpan staleAge)
    {
        if (!double.IsFinite(currentLimitAmps) || currentLimitAmps <= 0)
            throw new ArgumentOutOfRangeException(nameof(currentLimitAmps));
        if (!double.IsFinite(darkCurrentAmps) || darkCurrentAmps <= 0 || darkCurrentAmps >= currentLimitAmps)
            throw new ArgumentOutOfRangeException(nameof(darkCurrentAmps));
        if (!double.IsFinite(heatTripCelsius)) throw new ArgumentOutOfRangeException(nameof(heatTripCelsius));
        if (!double.IsFinite(ledRatingCelsius)) throw new ArgumentOutOfRangeException(nameof(ledRatingCelsius));
        if (!double.IsFinite(clearingCelsius) || clearingCelsius >= heatTripCelsius)
            throw new ArgumentOutOfRangeException(nameof(clearingCelsius));
        if (clearingHold <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(clearingHold));
        if (tripsToLockout < 1) throw new ArgumentOutOfRangeException(nameof(tripsToLockout));
        if (tripWindow <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(tripWindow));
        if (samplingPeriod <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(samplingPeriod));
        if (readDeadline <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(readDeadline));
        if (switchDeadline <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(switchDeadline));

        // A pass is stale only once it is older than a period and a read's whole deadline, never sooner.
        if (staleAge <= samplingPeriod + readDeadline) throw new ArgumentOutOfRangeException(nameof(staleAge));

        CurrentLimitAmps = currentLimitAmps;
        DarkCurrentAmps = darkCurrentAmps;
        HeatTripCelsius = heatTripCelsius;
        ClearingCelsius = clearingCelsius;
        ClearingHold = clearingHold;
        TripsToLockout = tripsToLockout;
        TripWindow = tripWindow;
        LedRatingCelsius = ledRatingCelsius;
        SamplingPeriod = samplingPeriod;
        ReadDeadline = readDeadline;
        SwitchDeadline = switchDeadline;
        StaleAge = staleAge;
    }

    /// <summary>The current above which the lights trip.</summary>
    public double CurrentLimitAmps { get; }

    /// <summary>
    /// The most current an output that is off may draw; more means it is lit, or leaking, when it shouldn't be.
    /// </summary>
    public double DarkCurrentAmps { get; }

    /// <summary>The board temperature above which the lights trip, or hold for the weather.</summary>
    public double HeatTripCelsius { get; }

    /// <summary>The board temperature below which a heat trip may clear.</summary>
    public double ClearingCelsius { get; }

    /// <summary>How long the board must stay below the clearing temperature before a heat trip clears.</summary>
    public TimeSpan ClearingHold { get; }

    /// <summary>How many trips within the window lock the lights out.</summary>
    public int TripsToLockout { get; }

    /// <summary>The window of running time a trip counts in.</summary>
    public TimeSpan TripWindow { get; }

    /// <summary>The LED's rated temperature, above which an exposure is recorded.</summary>
    public double LedRatingCelsius { get; }

    /// <summary>How often the driver's safety loop reads the hardware.</summary>
    public TimeSpan SamplingPeriod { get; }

    /// <summary>How long one read may take before monitoring counts as lost.</summary>
    public TimeSpan ReadDeadline { get; }

    /// <summary>How long one switch of the output may take before the lights are inhibited.</summary>
    public TimeSpan SwitchDeadline { get; }

    /// <summary>How old the last finished pass may be before monitoring counts as lost.</summary>
    public TimeSpan StaleAge { get; }
}
