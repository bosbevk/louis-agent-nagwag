using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Service.Camera.Watching;

/// <summary>
/// The signs of somebody that a watch goes by. Both sensors together may keep a camera open for as long as they go on,
/// and one alone for a minute after each new movement, so many minutes an hour.
/// </summary>
/// <remarks>
/// One sensor that says yes for hours may be a loose wire or a neighbour, and no camera may stay open for that. So only
/// a yes of the radar that follows its no is a new movement, or one more that the heat sensor's driver counted on its
/// line, and the time alone in an hour holds a wire that comes and goes. Whoever holds this keeps it to one thread at
/// a time.
/// </remarks>
internal sealed class WatchSigns(TimeProvider clock)
{
    private readonly TimeAlone _alone = new(clock);

    // Nobody saw the radar quiet or heard a count yet, so a sensor that says yes from the start makes no movement.
    private bool _wasRadarQuiet;
    private long? _heatMovements;
    private long? _radarAt;
    private long? _heatAt;
    private long? _radarCountedAt;
    private long? _togetherAt;
    private long? _movedAt;
    private long? _lookedAt;

    /// <summary>Whether a sensor noticed something lately, whichever it was.</summary>
    public bool WasSomethingNoticed => IsRecent(_radarAt) || IsRecent(_heatAt);

    /// <summary>
    /// Whether the radar's word counted lately, so that no sign means that it saw none. The heat sensor feels nobody
    /// who stands still, so its quiet alone never says that.
    /// </summary>
    public bool IsTheRadarCounted => IsRecent(_radarCountedAt);

    /// <summary>
    /// Whether a camera may open now: both noticed something lately, or one did and there is time left for it.
    /// </summary>
    public bool MayOpen => IsRecent(_togetherAt) || (WasSomethingNoticed && MayGoOn);

    /// <summary>Whether a camera that is open may stay so, with no sign of this very moment.</summary>
    public bool MayGoOn => FindTheEnd()?.FindTimeLeft(clock) > TimeSpan.Zero;

    /// <summary>Whether there was a new movement, and one sensor alone has no time left in this hour.</summary>
    public bool IsTheHourUsedUp =>
        FindTimeSince(_movedAt) < WatchLease.GoesOnAlone && _alone.FindLeft() == TimeSpan.Zero;

    /// <summary>When an open camera's time is over with no new sign, or none when there never was one.</summary>
    public SteadyMoment? FindTheEnd()
    {
        SteadyMoment? byBoth = _togetherAt is { } together
            ? SteadyMoment.After(WatchLease.GoesOnWithoutASign, together, clock)
            : null;
        if (_movedAt is not { } movedAt) return byBoth;

        var ofTheMovement = SteadyMoment.After(WatchLease.GoesOnAlone, movedAt, clock);
        var ofTheHour = SteadyMoment.After(_alone.FindLeft(), clock);
        var byOne = SteadyMoment.FindEarlier(ofTheMovement, ofTheHour);
        return byBoth is { } end ? SteadyMoment.FindLater(end, byOne) : byOne;
    }

    /// <summary>How long ago the time of an open camera was over, or nothing when it isn't.</summary>
    public TimeSpan FindTimeOverdue() => FindTimeSince(FindTheEnd());

    /// <summary>Hears one reading of the sensors.</summary>
    /// <param name="kept">What each sensor said, none when its word doesn't count.</param>
    /// <param name="heatMovements">How many new movements the heat sensor has counted by then.</param>
    public void Read(PresenceReply kept, long heatMovements)
    {
        var now = clock.GetTimestamp();
        if (kept.Radar is not null) _radarCountedAt = now;

        var byRadar = kept.Radar is { Detected: true };
        var byHeat = kept.Heat is { Detected: true };
        if ((byRadar && _wasRadarQuiet) || (byHeat && heatMovements > _heatMovements)) _movedAt = now;
        // A sensor whose word doesn't count says neither, so what it said last still holds.
        if (kept.Radar is not null) _wasRadarQuiet = !byRadar;
        if (kept.Heat is not null) _heatMovements = heatMovements;
        if (byRadar) _radarAt = now;
        if (byHeat) _heatAt = now;

        // They needn't notice it in the same reading: the heat sensor speaks for a moment, and the radar goes on.
        if ((byRadar || byHeat) && IsRecent(_radarAt) && IsRecent(_heatAt)) _togetherAt = now;
    }

    /// <summary>
    /// Counts the time since the last look in which the camera was open by one sensor alone. What both together allowed
    /// uses up nothing.
    /// </summary>
    /// <param name="heldUntil">Until when the last look let it be open; none when it didn't.</param>
    public void CountSinceTheLastLook(SteadyMoment? heldUntil)
    {
        if (heldUntil is not null && FindTimeSince(_lookedAt) is { } sinceTheLook)
        {
            var sinceBoth = FindTimeSince(_togetherAt) - WatchLease.GoesOnWithoutASign ?? TimeSpan.MaxValue;
            var byOne = sinceBoth < sinceTheLook ? sinceBoth : sinceTheLook;
            _alone.Add(byOne - FindTimeSince(heldUntil));
        }

        _lookedAt = clock.GetTimestamp();
    }

    /// <summary>Whether this was at most as long ago as a sign may be that opens a camera.</summary>
    private bool IsRecent(long? at) => FindTimeSince(at) <= WatchLease.OpensWithin;

    /// <summary>How long ago this was, on the steady clock, or none when it never was.</summary>
    private TimeSpan? FindTimeSince(long? at) => at is { } then ? clock.GetElapsedTime(then) : null;

    /// <summary>How long ago this moment came, or nothing when it is still to come.</summary>
    private TimeSpan FindTimeSince(SteadyMoment? moment) =>
        moment?.FindTimeLeft(clock) is { } left && left < TimeSpan.Zero ? -left : TimeSpan.Zero;
}
