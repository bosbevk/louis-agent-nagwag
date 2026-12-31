using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Service.Camera.Watching;

/// <summary>
/// The signs of somebody that a watch goes by. Both sensors together may keep a camera open for as long as they go on,
/// and one alone for five minutes, once, until both have noticed something again.
/// </summary>
/// <remarks>
/// One sensor that says yes for hours may be a loose wire or a neighbour, and no camera may stay open for that.
/// Whoever holds this keeps it to one thread at a time.
/// </remarks>
internal sealed class WatchSigns(TimeProvider clock)
{
    private long? _radarAt;
    private long? _heatAt;
    private long? _radarCountedAt;
    private long? _togetherAt;
    private long? _heldFrom;
    private bool _isAloneUsed;

    /// <summary>Whether a sensor noticed something lately, whichever it was.</summary>
    public bool WasSomethingNoticed => IsRecent(_radarAt) || IsRecent(_heatAt);

    /// <summary>
    /// Whether the radar's word counted lately, so that no sign means that it saw none. The heat sensor feels nobody
    /// who stands still, so its quiet alone never says that.
    /// </summary>
    public bool IsTheRadarCounted => IsRecent(_radarCountedAt);

    /// <summary>
    /// Whether a camera may open now: both noticed something lately, or one did and alone it still has its time.
    /// </summary>
    public bool MayOpen => IsRecent(_togetherAt) || (WasSomethingNoticed && (!_isAloneUsed || MayGoOn));

    /// <summary>Whether a camera that is open may stay so, with no sign of this very moment.</summary>
    public bool MayGoOn => FindTimeSince(_heldFrom) < WatchLease.GoesOnWithoutASign;

    /// <summary>When an open camera's time is over with no new sign of both, or none when it never began.</summary>
    public SteadyMoment? FindTheEnd() =>
        _heldFrom is { } from ? SteadyMoment.After(WatchLease.GoesOnWithoutASign, from, clock) : null;

    /// <summary>How long ago the time of an open camera was over, or nothing when it isn't.</summary>
    public TimeSpan FindTimeOverdue()
    {
        var overdue = FindTimeSince(_heldFrom) - WatchLease.GoesOnWithoutASign ?? TimeSpan.Zero;
        return overdue > TimeSpan.Zero ? overdue : TimeSpan.Zero;
    }

    /// <summary>Hears one reading of the sensors, each half none when its sensor's word doesn't count.</summary>
    public void Read(PresenceReply kept)
    {
        var now = clock.GetTimestamp();
        if (kept.Radar is not null) _radarCountedAt = now;

        var byRadar = kept.Radar is { Detected: true };
        var byHeat = kept.Heat is { Detected: true };
        if (byRadar) _radarAt = now;
        if (byHeat) _heatAt = now;

        // They needn't notice it in the same reading: the heat sensor speaks for a moment, and the radar goes on.
        if (!(byRadar || byHeat) || !IsRecent(_radarAt) || !IsRecent(_heatAt)) return;

        _togetherAt = _heldFrom = now;
        _isAloneUsed = false;
    }

    /// <summary>
    /// Notes that a camera is open by these signs, just now or still. That uses up what one sensor alone may do,
    /// whoever opened it, so nothing but both together gives an open camera more time.
    /// </summary>
    public void NoteOpen(bool isJustNow)
    {
        // One sensor's five minutes begin with its sign, and both together have set theirs as they were read.
        if (isJustNow && !_isAloneUsed && !IsRecent(_togetherAt)) _heldFrom = FindNewestSign();
        _isAloneUsed = true;
    }

    /// <summary>The last moment either sensor noticed something.</summary>
    private long? FindNewestSign() => _heatAt is null || _radarAt > _heatAt ? _radarAt : _heatAt;

    /// <summary>Whether this was at most as long ago as a sign may be that opens a camera.</summary>
    private bool IsRecent(long? at) => FindTimeSince(at) <= WatchLease.OpensWithin;

    /// <summary>How long ago this was, on the steady clock, or none when it never was.</summary>
    private TimeSpan? FindTimeSince(long? at) => at is { } then ? clock.GetElapsedTime(then) : null;
}
