namespace Nagwag.Devices.Drivers.Presence.Hardware;

/// <summary>
/// The limits of the fitted presence sensor, stated by the hardware that has them, so the service never picks them:
/// how often its lines are read, how long the heat sensor's sighting is held, how its faults are found, clear and latch
/// and when it goes unheard, when the radar counts as quiet, garbled, at odds with its line, or back, and when its link
/// is dropped and opened again.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record PresenceLimits
{
    /// <summary>
    /// The provisional limits until the bench times the sensor's own: the HC-SR501 on single trigger, whose highs were
    /// seen from about 0.4 s to 5 s but never timed finely, and the LD2410C, which reports about ten times a second.
    /// </summary>
    // A high longer than the lines' period meets a read, and a shorter one may still fall between two. The sighting is
    // held for four of the service's samples, so one that falls low again at once is still said at the next, even when
    // a sample is missed. The stuck bound is twice the longest high seen, a margin until a timed measurement replaces
    // it. The heat sensor is unheard once its line has gone unread for the same age the radar's frames get. The
    // radar is quiet after about twenty reports missed, garbled after about a second of refusals, and back after
    // about a second of good ones. Its no-one duration is the maker's default of 5 s until the radar's own setting
    // is read back, and its line and frames may disagree for that and 3 s more. Its lost link is opened again inside
    // the stale age the first time, so a short drop is healed before it is called quiet, and at most every 10 s,
    // well inside one health refresh; a link silent for three stale ages is dropped and opened afresh.
    public static PresenceLimits Provisional { get; } = new(
        linesPeriod: TimeSpan.FromMilliseconds(100), stuckHighBound: TimeSpan.FromSeconds(10),
        clearingHold: TimeSpan.FromSeconds(30), faultsToLatch: 3, faultWindow: TimeSpan.FromHours(24),
        staleAge: TimeSpan.FromSeconds(2), refusedRunToFault: 10, goodFramesToRecover: 10,
        crossCheckBound: TimeSpan.FromSeconds(8), noOneDuration: TimeSpan.FromSeconds(5),
        reopenFirstDelay: TimeSpan.FromMilliseconds(500), reopenMaxDelay: TimeSpan.FromSeconds(10),
        heatLineStaleAge: TimeSpan.FromSeconds(2), linkSilenceBound: TimeSpan.FromSeconds(6),
        sightingHold: TimeSpan.FromSeconds(2));

    /// <summary>Limits that hold together, or a refusal naming the one that doesn't.</summary>
    public PresenceLimits(TimeSpan linesPeriod, TimeSpan stuckHighBound, TimeSpan clearingHold, int faultsToLatch,
        TimeSpan faultWindow, TimeSpan staleAge, int refusedRunToFault, int goodFramesToRecover,
        TimeSpan crossCheckBound, TimeSpan noOneDuration, TimeSpan reopenFirstDelay, TimeSpan reopenMaxDelay,
        TimeSpan heatLineStaleAge, TimeSpan linkSilenceBound, TimeSpan sightingHold)
    {
        if (linesPeriod <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(linesPeriod));
        if (clearingHold <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(clearingHold));
        if (faultsToLatch < 1) throw new ArgumentOutOfRangeException(nameof(faultsToLatch));
        if (faultWindow <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(faultWindow));

        // A line is stuck only once it has stayed high across more than two reads, so a working pulse read late by
        // one period is never called stuck.
        if (stuckHighBound <= linesPeriod * 2) throw new ArgumentOutOfRangeException(nameof(stuckHighBound));

        // The heat sensor stops counting as heard only once its line has gone unread across more than two periods, so
        // a read late by one period is never silence.
        if (heatLineStaleAge <= linesPeriod * 2) throw new ArgumentOutOfRangeException(nameof(heatLineStaleAge));

        // A sighting that ended by the next read of the line would hold nothing.
        if (sightingHold <= linesPeriod) throw new ArgumentOutOfRangeException(nameof(sightingHold));

        // The radar's line is read once a period, and its frames are judged against it, so a working radar is never
        // called quiet, or at odds with its line, inside one period.
        if (staleAge <= linesPeriod) throw new ArgumentOutOfRangeException(nameof(staleAge));
        if (crossCheckBound <= linesPeriod) throw new ArgumentOutOfRangeException(nameof(crossCheckBound));
        if (refusedRunToFault < 1) throw new ArgumentOutOfRangeException(nameof(refusedRunToFault));
        if (goodFramesToRecover < 1) throw new ArgumentOutOfRangeException(nameof(goodFramesToRecover));

        // After someone leaves, the radar may keep reporting them for its no-one duration while its line has
        // dropped, or the other way round, so only a disagreement longer than that is a fault.
        if (noOneDuration < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(noOneDuration));
        if (crossCheckBound <= noOneDuration) throw new ArgumentOutOfRangeException(nameof(crossCheckBound));

        // A serial port may not close at once, so the link is never opened again without a wait.
        if (reopenFirstDelay <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(reopenFirstDelay));
        if (reopenMaxDelay < reopenFirstDelay) throw new ArgumentOutOfRangeException(nameof(reopenMaxDelay));

        // A silent link is dropped only after the radar's health already says it gives no response.
        if (linkSilenceBound <= staleAge) throw new ArgumentOutOfRangeException(nameof(linkSilenceBound));

        LinesPeriod = linesPeriod;
        StuckHighBound = stuckHighBound;
        ClearingHold = clearingHold;
        FaultsToLatch = faultsToLatch;
        FaultWindow = faultWindow;
        StaleAge = staleAge;
        RefusedRunToFault = refusedRunToFault;
        GoodFramesToRecover = goodFramesToRecover;
        CrossCheckBound = crossCheckBound;
        NoOneDuration = noOneDuration;
        ReopenFirstDelay = reopenFirstDelay;
        ReopenMaxDelay = reopenMaxDelay;
        HeatLineStaleAge = heatLineStaleAge;
        LinkSilenceBound = linkSilenceBound;
        SightingHold = sightingHold;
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

    /// <summary>
    /// How long the radar's line may say something else than its frames, or fail every read, before it is a fault.
    /// </summary>
    public TimeSpan CrossCheckBound { get; }

    /// <summary>How long the radar keeps reporting someone after they leave, as it is set to.</summary>
    public TimeSpan NoOneDuration { get; }

    /// <summary>How long the driver waits before it opens the radar's lost serial link again the first time.</summary>
    public TimeSpan ReopenFirstDelay { get; }

    /// <summary>The longest the driver waits between tries to open the radar's serial link again.</summary>
    public TimeSpan ReopenMaxDelay { get; }

    /// <summary>
    /// How old the heat sensor's last good read of its line may grow before the sensor stops counting as heard.
    /// </summary>
    public TimeSpan HeatLineStaleAge { get; }

    /// <summary>
    /// How long the radar's serial link may bring no bytes before the reader closes it and opens a fresh one.
    /// </summary>
    public TimeSpan LinkSilenceBound { get; }

    /// <summary>
    /// How long the heat sensor goes on saying someone is there after the last high read of its line, longer than two
    /// of the service's samples. Only the answer is held, never what the line's health is judged by.
    /// </summary>
    public TimeSpan SightingHold { get; }
}
