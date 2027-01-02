namespace Nagwag.Devices.Drivers.Presence.Hardware;

/// <summary>
/// The limits of the fitted presence sensor, stated by the hardware that has them, so the service never picks them:
/// how its lines are read and the reads that fail noted, how the heat sensor's sighting is held and its faults are
/// found, clear and latch, when the radar counts as quiet, garbled, at odds with its line, or back, and when its link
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
    // it, and a low lasts once it is ten reads long, under half of the 2.18 s that was the shortest low a working
    // sensor was timed at. The heat sensor is unheard once its line has gone unread for the same age the radar's
    // frames get. The radar is quiet after about twenty reports missed, garbled after about a second of refusals, and
    // back after about a second of good ones. Its no-one duration is the maker's default of 5 s until the radar's own
    // setting is read back, and its line and frames may disagree for that and 3 s more. Its lost link is opened again
    // inside the stale age the first time, so a short drop is healed before it is called quiet, and at most every
    // 10 s, well inside a health refresh of half a minute; a link silent for three stale ages is dropped and opened
    // afresh.
    // A line that fails every other read writes one line a minute to the log, where it would write five a second.
    public static PresenceLimits Provisional { get; } = new(
        linesPeriod: TimeSpan.FromMilliseconds(100), stuckHighBound: TimeSpan.FromSeconds(10),
        clearingHold: TimeSpan.FromSeconds(30), faultsToLatch: 3, faultWindow: TimeSpan.FromHours(24),
        staleAge: TimeSpan.FromSeconds(2), refusedRunToFault: 10, goodFramesToRecover: 10,
        crossCheckBound: TimeSpan.FromSeconds(8), noOneDuration: TimeSpan.FromSeconds(5),
        reopenFirstDelay: TimeSpan.FromMilliseconds(500), reopenMaxDelay: TimeSpan.FromSeconds(10),
        heatLineStaleAge: TimeSpan.FromSeconds(2), linkSilenceBound: TimeSpan.FromSeconds(6),
        sightingHold: TimeSpan.FromSeconds(2), lastingLow: TimeSpan.FromSeconds(1),
        unreadableNoteGap: TimeSpan.FromSeconds(60));

    /// <summary>
    /// The sensor's own limits with these seven numbers in them, or a refusal naming the one that is looser than its
    /// own or doesn't hold together with the rest.
    /// </summary>
    public static PresenceLimits Create(TimeSpan linesPeriod, TimeSpan linkSilenceBound, int faultsToLatch,
        TimeSpan faultWindow, TimeSpan reopenFirstDelay, TimeSpan reopenMaxDelay, TimeSpan unreadableNoteGap)
    {
        // Wires looked at less often miss a short movement, and a lost radar tried later is heard later.
        var own = Provisional;
        ArgumentOutOfRangeException.ThrowIfGreaterThan(linesPeriod, own.LinesPeriod);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(linkSilenceBound, own.LinkSilenceBound);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(reopenFirstDelay, own.ReopenFirstDelay);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(reopenMaxDelay, own.ReopenMaxDelay);

        // Neither way is safe for these two: a sensor given up too late hides people behind its false word, and one
        // given up too soon is gone until the next start.
        ArgumentOutOfRangeException.ThrowIfNotEqual(faultsToLatch, own.FaultsToLatch);
        ArgumentOutOfRangeException.ThrowIfNotEqual(faultWindow, own.FaultWindow);

        return new PresenceLimits(linesPeriod: linesPeriod, stuckHighBound: own.StuckHighBound,
            clearingHold: own.ClearingHold, faultsToLatch: faultsToLatch, faultWindow: faultWindow,
            staleAge: own.StaleAge, refusedRunToFault: own.RefusedRunToFault,
            goodFramesToRecover: own.GoodFramesToRecover, crossCheckBound: own.CrossCheckBound,
            noOneDuration: own.NoOneDuration, reopenFirstDelay: reopenFirstDelay, reopenMaxDelay: reopenMaxDelay,
            heatLineStaleAge: own.HeatLineStaleAge, linkSilenceBound: linkSilenceBound,
            sightingHold: own.SightingHold, lastingLow: own.LastingLow, unreadableNoteGap: unreadableNoteGap);
    }

    /// <summary>Limits that hold together, or a refusal naming the one that doesn't.</summary>
    public PresenceLimits(TimeSpan linesPeriod, TimeSpan stuckHighBound, TimeSpan clearingHold, int faultsToLatch,
        TimeSpan faultWindow, TimeSpan staleAge, int refusedRunToFault, int goodFramesToRecover,
        TimeSpan crossCheckBound, TimeSpan noOneDuration, TimeSpan reopenFirstDelay, TimeSpan reopenMaxDelay,
        TimeSpan heatLineStaleAge, TimeSpan linkSilenceBound, TimeSpan sightingHold, TimeSpan lastingLow,
        TimeSpan unreadableNoteGap)
    {
        if (linesPeriod <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(linesPeriod));
        if (faultsToLatch < 1) throw new ArgumentOutOfRangeException(nameof(faultsToLatch));
        if (faultWindow <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(faultWindow));

        // A line is stuck only once it has stayed high across more than two reads, so a working pulse read late by
        // one period is never called stuck.
        if (stuckHighBound <= linesPeriod * 2) throw new ArgumentOutOfRangeException(nameof(stuckHighBound));

        // A low that lasted after a single read would count every touch of a loose wire, and one as long as the stuck
        // bound could never save a working line from being called stuck.
        if (lastingLow <= linesPeriod || lastingLow >= stuckHighBound)
            throw new ArgumentOutOfRangeException(nameof(lastingLow));

        // The heat sensor stops counting as heard only once its line has gone unread across more than two periods, so
        // a read late by one period is never silence.
        if (heatLineStaleAge <= linesPeriod * 2) throw new ArgumentOutOfRangeException(nameof(heatLineStaleAge));

        // A sighting that ended by the next read of the line would hold nothing.
        if (sightingHold <= linesPeriod) throw new ArgumentOutOfRangeException(nameof(sightingHold));

        // A stuck line's fault clears only after its last sighting has ended, so a sensor that counts again never still
        // says what the fault made it see.
        if (clearingHold <= sightingHold) throw new ArgumentOutOfRangeException(nameof(clearingHold));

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
        if (unreadableNoteGap <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(unreadableNoteGap));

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
        LastingLow = lastingLow;
        UnreadableNoteGap = unreadableNoteGap;
    }

    /// <summary>How often the driver reads the sensor's output lines.</summary>
    public TimeSpan LinesPeriod { get; }

    /// <summary>
    /// How long after the heat sensor's line last showed a lasting low, or was first read, a high read is a fault. A
    /// line that only touches low now and then is as stuck as one that never falls.
    /// </summary>
    public TimeSpan StuckHighBound { get; }

    /// <summary>
    /// How long the heat sensor's line must read low without a break before that low counts against its being stuck,
    /// and makes the next high a new movement.
    /// </summary>
    public TimeSpan LastingLow { get; }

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

    /// <summary>How long the driver waits before it notes again that the same line couldn't be read.</summary>
    public TimeSpan UnreadableNoteGap { get; }
}
