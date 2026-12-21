namespace Nagwag.Devices.Drivers.Presence.Hardware;

/// <summary>
/// The limits of the fitted presence sensor, stated by the hardware that has them, so the service never picks them:
/// how often its lines are read, how the heat sensor's faults are found, clear and latch, and when the radar counts
/// as quiet, garbled, at odds with its line, or back.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record PresenceLimits
{
    /// <summary>
    /// The provisional limits until the bench times the sensor's own: the HC-SR501 on single trigger, whose delay
    /// was read by eye at 3 to 5 s, and the LD2410C, which reports about ten times a second.
    /// </summary>
    // The lines are read at the service's present pace, under half the PIR's shortest high, so no pulse falls between
    // two reads; the stuck bound is twice the longest delay seen, a margin until a timed measurement replaces it. The
    // radar is quiet after about twenty reports missed, garbled after about a second of refusals, back after about a
    // second of good ones, and its line may lag its frames by up to four reads of it.
    public static PresenceLimits Provisional { get; } = new(
        linesPeriod: TimeSpan.FromMilliseconds(500), stuckHighBound: TimeSpan.FromSeconds(10),
        clearingHold: TimeSpan.FromSeconds(30), faultsToLatch: 3, faultWindow: TimeSpan.FromHours(24),
        staleAge: TimeSpan.FromSeconds(2), refusedRunToFault: 10, goodFramesToRecover: 10,
        crossCheckBound: TimeSpan.FromSeconds(2));

    /// <summary>Limits that hold together, or a refusal naming the one that doesn't.</summary>
    public PresenceLimits(TimeSpan linesPeriod, TimeSpan stuckHighBound, TimeSpan clearingHold, int faultsToLatch,
        TimeSpan faultWindow, TimeSpan staleAge, int refusedRunToFault, int goodFramesToRecover,
        TimeSpan crossCheckBound)
    {
        if (linesPeriod <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(linesPeriod));
        if (clearingHold <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(clearingHold));
        if (faultsToLatch < 1) throw new ArgumentOutOfRangeException(nameof(faultsToLatch));
        if (faultWindow <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(faultWindow));

        // A line is stuck only once it has stayed high across more than two reads, so a working pulse read late by
        // one period is never called stuck.
        if (stuckHighBound <= linesPeriod * 2) throw new ArgumentOutOfRangeException(nameof(stuckHighBound));

        // The radar's line is read once a period, and its frames are judged against it, so a working radar is never
        // called quiet, or at odds with its line, inside one period.
        if (staleAge <= linesPeriod) throw new ArgumentOutOfRangeException(nameof(staleAge));
        if (crossCheckBound <= linesPeriod) throw new ArgumentOutOfRangeException(nameof(crossCheckBound));
        if (refusedRunToFault < 1) throw new ArgumentOutOfRangeException(nameof(refusedRunToFault));
        if (goodFramesToRecover < 1) throw new ArgumentOutOfRangeException(nameof(goodFramesToRecover));

        LinesPeriod = linesPeriod;
        StuckHighBound = stuckHighBound;
        ClearingHold = clearingHold;
        FaultsToLatch = faultsToLatch;
        FaultWindow = faultWindow;
        StaleAge = staleAge;
        RefusedRunToFault = refusedRunToFault;
        GoodFramesToRecover = goodFramesToRecover;
        CrossCheckBound = crossCheckBound;
    }

    /// <summary>How often the driver reads the sensor's output lines.</summary>
    public TimeSpan LinesPeriod { get; }

    /// <summary>How long the heat sensor's line may stay high after its last low read before it is a fault.</summary>
    public TimeSpan StuckHighBound { get; }

    /// <summary>How long the heat sensor's line must read low without a break before its fault clears.</summary>
    public TimeSpan ClearingHold { get; }

    /// <summary>How many heat sensor faults within the window lock it out.</summary>
    public int FaultsToLatch { get; }

    /// <summary>The window a heat sensor fault counts in.</summary>
    public TimeSpan FaultWindow { get; }

    /// <summary>How old the radar's last good frame may grow before the radar stops counting as heard.</summary>
    public TimeSpan StaleAge { get; }

    /// <summary>How many refused frames in a row, since the radar's last good one, are a fault.</summary>
    public int RefusedRunToFault { get; }

    /// <summary>How many good frames in a row, agreeing with the radar's line, clear its fault.</summary>
    public int GoodFramesToRecover { get; }

    /// <summary>How long the radar's line and its frames may say different things before it is a fault.</summary>
    public TimeSpan CrossCheckBound { get; }
}
