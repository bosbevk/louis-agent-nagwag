using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Service.Camera.Watching;

namespace Nagwag.Devices.Service.FastPhotos.Keeping;

/// <summary>
/// Keeps one photo every half second for as long as a watch may have the camera open, and tells each one that was due
/// and didn't come. The watch's loop and whoever reads the camera both call it.
/// </summary>
internal sealed class HeldPhotos(WatchPhotos photos, TimeProvider clock)
{
    /// <summary>How far apart the photos are.</summary>
    public static TimeSpan Pace { get; } = TimeSpan.FromSeconds(0.5);

    /// <summary>
    /// The least time between two that are kept. The camera's own beat isn't even, and one that comes a little early is
    /// still the next one.
    /// </summary>
    private static readonly TimeSpan LeastApart = Pace * 0.75;

    /// <summary>How long photos may wait for whoever reads them, in all.</summary>
    private static readonly TimeSpan LongestWaiting = Pace * OpenCameraLimits.MostWaiting;

    /// <summary>
    /// How long after the newest photo a watch may end with nothing wrong: the pace under way as the camera closed,
    /// that photo's own way here, and the wait until the loop looks again. From here on a silence is a failure.
    /// </summary>
    private static readonly TimeSpan LongestBeforeAnEnd = Pace * 3;

    private readonly Lock _gate = new();

    // Until when every photo that was due is kept or told as missing, on the steady clock, or none with no watch open.
    private long? _toldUntil;

    // The moment the watch ends by itself, by the newest word of it. Its camera may stay open after that.
    private SteadyMoment _endsAt;

    // When the newest photo kept was taken, or due if it came early, or none when the next is the first after a while.
    private DateTimeOffset? _lastTakenAt;

    // The newest photo since then that came too early to be the next, for when the next one doesn't come.
    private CameraFrame? _early;

    // Why the camera gave none when somebody last said so, or none since a photo came. A watch begins with an opening.
    private GapReason? _whyNone;

    // Whether the camera failed since the last telling, with no photo due yet to tell it by.
    private bool _hasUntoldFailure;

    /// <summary>A watch may have photos until this moment, just now or still, so they are due.</summary>
    public void Begin(SteadyMoment until)
    {
        lock (_gate)
        {
            _endsAt = until;
            if (_toldUntil is not null) return;

            _toldUntil = clock.GetTimestamp();
            (_whyNone, _hasUntoldFailure) = (GapReason.CameraOpening, false);
        }
    }

    /// <summary>Takes one photo of the open camera, and keeps it if one is due and a watch is open.</summary>
    public void Keep(CameraFrame frame)
    {
        lock (_gate)
        {
            if (_toldUntil is not { } since || WasTakenAfterTheEnd(frame)) return;

            var passed = FindTimeBefore(frame, clock.GetElapsedTime(since));
            if (_lastTakenAt is not null && passed < LeastApart)
            {
                _early = frame;
                return;
            }

            // As many as fit between the two, and this photo is the last of them itself. One that came early fills the
            // first place, since the camera did give it.
            var missing = Math.Max(0, CountDue(passed + Pace / 2) - 1);
            if (missing > 0 && _early is { } first)
            {
                photos.Keep(first);
                missing--;
            }

            photos.NoteMissing(missing, _whyNone ?? GapReason.CameraFailed);
            photos.Keep(frame);
            (_early, _whyNone, _hasUntoldFailure) = (null, null, false);

            // After one that came early the next is due no sooner, or a fast camera would have more of them kept.
            var early = _lastTakenAt is not null && passed < Pace ? Pace - passed : TimeSpan.Zero;
            _toldUntil = clock.GetTimestamp() + (long)(early.TotalSeconds * clock.TimestampFrequency);
            _lastTakenAt = frame.TakenAtUtc + early;
        }
    }

    /// <summary>Tells the photos that were due until now as missing for this reason, the camera giving none.</summary>
    public void NoteNone(GapReason reason)
    {
        lock (_gate)
        {
            if (_toldUntil is null) return;

            var hasJustFailed = reason is GapReason.CameraFailed && _whyNone != reason;
            _whyNone = reason;
            _hasUntoldFailure = TellMissing(reason) == 0 && (hasJustFailed || _hasUntoldFailure);
        }
    }

    /// <summary>
    /// The watch may not have the camera open any more. What was due until now is told as missing, and an end by the
    /// heat or after a failure nobody was told of always as at least one, so whoever reads the photos hears of it. A
    /// normal end shortly after a photo misses none.
    /// </summary>
    public void End(bool isByHeat)
    {
        lock (_gate)
        {
            if (_toldUntil is not { } since) return;

            var reason = isByHeat ? GapReason.Heat : _whyNone ?? GapReason.CameraFailed;
            var isNormal = !isByHeat && _whyNone is null && clock.GetElapsedTime(since) < LongestBeforeAnEnd;
            if (!isNormal && TellMissing(reason) == 0 && (isByHeat || _hasUntoldFailure)) photos.NoteMissing(1, reason);
            _toldUntil = null;
            (_early, _lastTakenAt) = (null, null);
        }
    }

    /// <summary>
    /// Whether the watch was over when this photo was taken, before the loop has said so. One that only had to wait is
    /// still the watch's.
    /// </summary>
    private bool WasTakenAfterTheEnd(CameraFrame frame)
    {
        // The time of day may have been set meanwhile, and a photo never waits longer than that.
        var age = clock.GetUtcNow() - frame.TakenAtUtc;
        var waited = age > TimeSpan.Zero && age <= LongestWaiting ? age : TimeSpan.Zero;
        return _endsAt.FindTimeLeft(clock) + waited < TimeSpan.Zero;
    }

    /// <summary>Tells every whole pace since the last photo or telling as missing, and gives their count.</summary>
    private int TellMissing(GapReason reason)
    {
        if (_toldUntil is not { } since) return 0;

        var passed = clock.GetElapsedTime(since);
        var due = CountDue(passed);
        if (due == 0) return 0;

        photos.NoteMissing(due, reason);

        // What is left of the pace under way counts for the next one.
        var left = TimeSpan.FromTicks(passed.Ticks % Pace.Ticks);
        _toldUntil = clock.GetTimestamp() - (long)(left.TotalSeconds * clock.TimestampFrequency);
        (_early, _lastTakenAt) = (null, null);
        return due;
    }

    /// <summary>
    /// How long before this photo the last one was taken. The photo's own time says it best, since photos may have
    /// waited, unless the time of day was set meanwhile: then the time they came says it.
    /// </summary>
    private TimeSpan FindTimeBefore(CameraFrame frame, TimeSpan betweenComing)
    {
        var betweenTaking = frame.TakenAtUtc - _lastTakenAt;
        var isLikely = betweenTaking > -Pace && betweenTaking <= betweenComing + LongestWaiting;
        return isLikely ? betweenTaking!.Value : betweenComing;
    }

    /// <summary>
    /// How many photos were due in this time. No watch outlives its last asking by more, so a loop that slept for an
    /// hour never tells an hour of them.
    /// </summary>
    private static int CountDue(TimeSpan time) =>
        (int)((time < WatchLease.HoldsFor ? time : WatchLease.HoldsFor).Ticks / Pace.Ticks);
}
