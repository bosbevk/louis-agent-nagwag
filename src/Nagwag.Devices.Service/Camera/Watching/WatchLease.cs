using Nagwag.Devices.Contract.Camera.Watching;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Service.Camera.Watching;

/// <summary>
/// Says whether the camera may be open for a watch: while a program goes on asking for it, and only after the Eye's own
/// sensors noticed something. The heat and the Eye's state always come first.
/// </summary>
/// <remarks>
/// A lease: the permission ends by itself soon after the last time somebody asked, so a program that dies or loses its
/// connection never leaves the camera open. All programs share it, and there is no way to end it early, or one of them
/// could close the camera on another.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class WatchLease(TimeProvider clock)
{
    private readonly Lock _gate = new();
    private readonly WatchSigns _signs = new(clock);
    private long? _renewedAt;
    private WatchReply? _last;
    private SteadyMoment? _heldUntil;

    /// <summary>How long the watch holds after somebody last asked for it.</summary>
    public static TimeSpan HoldsFor { get; } = TimeSpan.FromSeconds(10);

    /// <summary>How old the sensors' last sign may be for the camera to open.</summary>
    public static TimeSpan OpensWithin { get; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// How long an open camera goes on without a new sign of both sensors, however often somebody asks.
    /// </summary>
    public static TimeSpan GoesOnWithoutASign { get; } = TimeSpan.FromMinutes(5);

    /// <summary>How long a new movement that only one sensor noticed lets the camera be open.</summary>
    public static TimeSpan GoesOnAlone { get; } = TimeSpan.FromMinutes(1);

    /// <summary>How long the camera may be open in any hour by one sensor alone, both sensors' time together.</summary>
    public static TimeSpan AnHourAlone { get; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// The moment until which the last look lets the camera be held open, if nobody asks and nothing is noticed after
    /// it. There is none unless that look said open, and only another look changes it.
    /// </summary>
    public SteadyMoment? HeldUntil
    {
        get
        {
            lock (_gate) return _heldUntil;
        }
    }

    /// <summary>
    /// Hears one reading of the sensors, with only the halves that count. A half that is missing says nothing, neither
    /// that somebody is there nor that nobody is.
    /// </summary>
    /// <param name="kept">The halves that count.</param>
    /// <param name="heatMovements">How many new movements the heat sensor has counted by then.</param>
    public void Read(PresenceReply kept, long heatMovements)
    {
        lock (_gate) _signs.Read(kept, heatMovements);
    }

    /// <summary>
    /// A program asks for the watch, now or on, and hears what the Eye's last look gave. Asking never opens the camera:
    /// only the next look does, so a first answer may still say that nobody asked.
    /// </summary>
    public WatchReply Renew()
    {
        lock (_gate)
        {
            // A watch that ran out since the last look has ended, and this one needs a sign of its own.
            if (_last is null || (IsHeld(_last) && !IsRenewed()))
                Tell(WatchState.NotAllowed, WatchReason.NotRenewed);

            _renewedAt = clock.GetTimestamp();
            return _last!;
        }
    }

    /// <summary>
    /// What the watch has now, for the Eye itself, by what comes first at this moment. Only this ever says open. It
    /// asks for nothing, so it keeps no watch going.
    /// </summary>
    public WatchReply Look(WatchConditions now)
    {
        lock (_gate)
        {
            // Before anything is decided, so what was open until now is off the hour's time.
            _signs.CountSinceTheLastLook(_heldUntil);
            var (state, reason) = Decide(now);
            var told = Tell(state, reason);

            // Worked out here and not when it is asked for, so somebody who asks after a watch ran out never moves it.
            _heldUntil = told.State is WatchState.Open ? FindTheEnd() : null;
            return told;
        }
    }

    /// <summary>When an open watch ends by itself: by nobody asking or by no sign, whichever comes first.</summary>
    private SteadyMoment? FindTheEnd()
    {
        if (_renewedAt is not { } renewedAt || _signs.FindTheEnd() is not { } bySigns) return null;

        return SteadyMoment.FindEarlier(SteadyMoment.After(HoldsFor, renewedAt, clock), bySigns);
    }

    /// <summary>Keeps this answer as the last one, with the time of the one before while it says the same.</summary>
    private WatchReply Tell(WatchState state, WatchReason? reason)
    {
        if (_last is { } last && last.State == state && last.Reason == reason) return last;

        _last = new WatchReply(state, reason, clock.GetUtcNow() - FindTimeSinceTheEnd(reason));
        return _last;
    }

    /// <summary>What comes first wins: the heat, the Eye's state, somebody asking, and then a sign.</summary>
    private (WatchState State, WatchReason? Reason) Decide(WatchConditions now)
    {
        if (now.Heat is not { } heat) return (WatchState.Stopped, WatchReason.HeatUnread);

        // Nobody knowing how warm it is slows or stops the camera too, and is never told as a warm camera.
        var byHeat = heat.Reason is PartReason.HeatUnread ? WatchReason.HeatUnread : WatchReason.Heat;
        if (heat.Stage is not (WarmthStage.Normal or WarmthStage.Slowed)) return (WatchState.Stopped, byHeat);
        if (!now.IsAllowedByState) return (WatchState.NotAllowed, WatchReason.DeviceState);
        if (!IsRenewed()) return (WatchState.NotAllowed, WatchReason.NotRenewed);

        var isSlowed = heat.Stage is WarmthStage.Slowed;
        if (!HasSignFor(isSlowed)) return (WatchState.NotAllowed, FindWhyNoSignHolds());

        return isSlowed ? (WatchState.Slowed, byHeat) : (WatchState.Open, null);
    }

    /// <summary>
    /// Whether the signs are enough. A watch that goes on as it was, or with less, needs less of them than one that
    /// begins, or that opens the camera again after the heat had it closed.
    /// </summary>
    private bool HasSignFor(bool isSlowed)
    {
        var goesOn = _last?.State is WatchState.Open || (isSlowed && _last?.State is WatchState.Slowed);
        return goesOn ? _signs.MayGoOn : _signs.MayOpen;
    }

    /// <summary>Why the signs aren't enough, which never says that nobody is there.</summary>
    private WatchReason FindWhyNoSignHolds()
    {
        if (_signs.IsTheHourUsedUp) return WatchReason.OneSensorUsedUp;
        if (_signs.WasSomethingNoticed) return WatchReason.OneSensorAlone;
        return _signs.IsTheRadarCounted ? WatchReason.NoSign : WatchReason.SensorsNotCounted;
    }

    /// <summary>
    /// How long ago a watch that was going on really ended, when its own time was over before anybody looked.
    /// </summary>
    private TimeSpan FindTimeSinceTheEnd(WatchReason? reason)
    {
        if (!IsHeld(_last)) return TimeSpan.Zero;

        return reason switch
        {
            WatchReason.NotRenewed => FindTimeSinceRenewed() - HoldsFor ?? TimeSpan.Zero,
            WatchReason.NoSign or WatchReason.OneSensorAlone or WatchReason.OneSensorUsedUp or
                WatchReason.SensorsNotCounted => _signs.FindTimeOverdue(),
            _ => TimeSpan.Zero
        };
    }

    /// <summary>Whether somebody asked for the watch lately enough for it to hold.</summary>
    private bool IsRenewed() => FindTimeSinceRenewed() < HoldsFor;

    /// <summary>How long ago somebody last asked, on the steady clock, or none when nobody did.</summary>
    private TimeSpan? FindTimeSinceRenewed() => _renewedAt is { } at ? clock.GetElapsedTime(at) : null;

    /// <summary>Whether this answer lets the camera take photos for a watch, open or slowed.</summary>
    private static bool IsHeld(WatchReply? reply) => reply?.State is WatchState.Open or WatchState.Slowed;
}
