using Nagwag.Packs.Watch.Noticing.Asking;

namespace Nagwag.Packs.Watch.Noticing;

/// <summary>
/// Makes notices of the answers about the Eye's two sensors, by when each comes. It asks nothing itself, and serves one
/// caller at a time.
/// </summary>
internal sealed class NoticeWatch
{
    private readonly ListeningLimits _limits;
    private readonly TimeProvider _clock;
    private readonly long _start;
    private readonly SensorWatch _motionSensor;
    private readonly SensorWatch _radar;

    // When the newest movement began, and who has noticed it so far. Before the first one, that is neither.
    private SensorWatch.Moment _movementBegan;
    private NoticingSensors _movementBy;

    /// <summary>A watch that starts now, and has heard nothing yet.</summary>
    public NoticeWatch(ListeningLimits limits, TimeProvider clock)
    {
        _limits = limits;
        _clock = clock;
        _start = clock.GetTimestamp();

        var now = Now();
        _motionSensor = new SensorWatch(NoticingSensors.MotionSensor, limits, now);
        _radar = new SensorWatch(NoticingSensors.Radar, limits, now);
    }

    /// <summary>What this answer, which came just now, is worth telling; often nothing.</summary>
    public IReadOnlyList<Notice> Take(PresenceAnswer answer)
    {
        var now = Now();
        if (answer.IsRefused)
        {
            _motionSensor.HearTheEye(now);
            _radar.HearTheEye(now);
            return [];
        }

        var motionSensor = _motionSensor.Read(answer.MotionSensor, now);
        var radar = _radar.Read(answer.Radar, now);
        return
        [
            .. Share(motionSensor.Gap, radar.Gap),
            .. Share(motionSensor.HeardAgain, radar.HeardAgain),
            .. PlaceYes(motionSensor.NewYesBy | radar.NewYesBy, now),
            .. Look()
        ];
    }

    /// <summary>Tells of each sensor that can't be heard, once, when that has lasted long enough by now.</summary>
    public IReadOnlyList<Notice> Look()
    {
        var now = Now();
        return Share(
            IsWatched(_motionSensor) ? _motionSensor.TellSilence(now) : null,
            IsWatched(_radar) ? _radar.TellSilence(now) : null);
    }

    /// <summary>How long until a silence has to be told, never below zero; none when none is left to tell.</summary>
    public TimeSpan? FindTimeLeft()
    {
        var now = Now();
        SensorWatch[] sensors = [_motionSensor, _radar];
        return sensors.Where(IsWatched).Min(sensor => sensor.FindTimeLeft(now));
    }

    /// <summary>
    /// Whether this sensor's silence is worth telling. Once the other one was heard, one that never was may not be
    /// there at all.
    /// </summary>
    private bool IsWatched(SensorWatch sensor) => sensor.WasRead || (!_motionSensor.WasRead && !_radar.WasRead);

    /// <summary>What a new yes is worth, by one sensor or both: a movement, or a name for the one before.</summary>
    private IReadOnlyList<Notice> PlaceYes(NoticingSensors by, SensorWatch.Moment now)
    {
        if (by is NoticingSensors.None) return [];

        // Only the sensor that isn't in the movement yet can join it. The same one once more saw something new.
        var isTheOther = _movementBy is not NoticingSensors.None && (_movementBy & by) is NoticingSensors.None;
        if (isTheOther && now.TimeSince(_movementBegan) <= _limits.Together)
        {
            _movementBy |= by;
            return [new Notice.Joined(_movementBegan.Time, by)];
        }

        _movementBegan = now;
        _movementBy = by;
        return [new Notice.Movement(now.Time, by)];
    }

    /// <summary>What the two sensors have to tell. It is one notice when only the name differs.</summary>
    private static IReadOnlyList<Notice> Share(Notice? motionSensor, Notice? radar) => (motionSensor, radar) switch
    {
        ({ } one, { } other) when one with { By = other.By } == other => [one with { By = one.By | other.By }],
        ({ } one, { } other) => [one, other],
        ({ } only, null) => [only],
        (null, { } only) => [only],
        _ => []
    };

    /// <summary>This moment, by both clocks.</summary>
    private SensorWatch.Moment Now() => new(_clock.GetUtcNow(), _clock.GetElapsedTime(_start));
}
