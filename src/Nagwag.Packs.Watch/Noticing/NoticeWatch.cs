using Nagwag.Packs.Watch.Noticing.Asking;
using Nagwag.Packs.Watch.Noticing.State;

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
    private readonly NoticingSensors _listened;
    private SensorWatch.Moment _answered;
    private bool _toldEyeSilent;

    // When the newest movement began, and who has noticed it so far. Before the first one, that is neither.
    private SensorWatch.Moment _movementBegan;
    private NoticingSensors _movementBy;

    /// <summary>A watch that starts now, and has heard nothing yet.</summary>
    /// <param name="limits">How long a silence and a movement last.</param>
    /// <param name="clock">The time.</param>
    /// <param name="listened">
    /// The sensors the Eye has. Each is watched from the start, and what the Eye says of another is left unread.
    /// </param>
    public NoticeWatch(ListeningLimits limits, TimeProvider clock, NoticingSensors listened)
    {
        _listened = listened;
        _limits = limits;
        _clock = clock;
        _start = clock.GetTimestamp();

        var now = Now();
        _answered = now;
        _motionSensor = new SensorWatch(NoticingSensors.MotionSensor, limits, now);
        _radar = new SensorWatch(NoticingSensors.Radar, limits, now);
    }

    /// <summary>What the sensors say together now; out while the Eye or each of them can't be heard.</summary>
    public SensorsNow SensorsNow
    {
        get
        {
            if (_toldEyeSilent) return SensorsNow.Out;

            var now = Now();
            var motion = IsListened(NoticingSensors.MotionSensor) ? _motionSensor.SaysNow(now) : SensorsNow.Out;
            var radar = IsListened(NoticingSensors.Radar) ? _radar.SaysNow(now) : SensorsNow.Out;
            var both = motion > radar ? motion : radar;
            var allHeard = (!IsListened(NoticingSensors.MotionSensor) || _motionSensor.IsHeard(now)) &&
                           (!IsListened(NoticingSensors.Radar) || _radar.IsHeard(now));
            return both is SensorsNow.Nothing && !allHeard ? SensorsNow.PartlyOut : both;
        }
    }

    /// <summary>What this answer, which came just now, is worth telling; often nothing.</summary>
    public IReadOnlyList<Notice> Take(PresenceAnswer answer)
    {
        var now = Now();
        IReadOnlyList<Notice> first = [];
        if (answer.EyeAnswered)
        {
            _answered = now;
            if (_toldEyeSilent)
            {
                _toldEyeSilent = false;
                _motionSensor.ListenAfresh(now);
                _radar.ListenAfresh(now);
                first = [new Notice.AnswersAgain(now.Time, _listened)];
            }
        }

        if (answer.IsRefused)
        {
            _motionSensor.HearTheEye(now);
            _radar.HearTheEye(now);
            return first;
        }

        var motionSensor = _motionSensor.Read(Heed(NoticingSensors.MotionSensor, answer.MotionSensor), now);
        var radar = _radar.Read(Heed(NoticingSensors.Radar, answer.Radar), now);
        var fromTheStart = motionSensor.FromTheStartBy | radar.FromTheStartBy;
        return
        [
            .. first,
            .. Share(motionSensor.Gap, radar.Gap),
            .. Share(motionSensor.HeardAgain, radar.HeardAgain),
            .. PlaceYes(motionSensor.NewYesBy | radar.NewYesBy, fromTheStart, now),
            .. Look()
        ];
    }

    /// <summary>The Eye's silence covers every sensor until the Eye answers again.</summary>
    private bool Watching => _listened != NoticingSensors.None && !_toldEyeSilent;

    /// <summary>The Eye's silence comes first. Otherwise tell together the sensors that fell silent together.</summary>
    public IReadOnlyList<Notice> Look()
    {
        if (!Watching) return [];
        var now = Now();
        if (now.TimeSince(_answered) >= _limits.Silence)
        {
            _toldEyeSilent = true;
            return [Silence(_listened) with { EyeSilentSince = _answered.Time }];
        }

        var silent = NoticingSensors.None;
        if (IsListened(NoticingSensors.MotionSensor) && _motionSensor.FindTimeLeft(now) == TimeSpan.Zero)
            silent |= NoticingSensors.MotionSensor;
        if (IsListened(NoticingSensors.Radar) && _radar.FindTimeLeft(now) == TimeSpan.Zero)
            silent |= NoticingSensors.Radar;
        return silent == NoticingSensors.None ? [] : [Silence(silent)];
    }

    /// <summary>Of the sensors named, the last one heard gives the time to tell.</summary>
    private Notice.CantHear Silence(NoticingSensors by)
    {
        if (by.HasFlag(NoticingSensors.MotionSensor)) _motionSensor.MarkTold();
        if (by.HasFlag(NoticingSensors.Radar)) _radar.MarkTold();
        var motion = _motionSensor.LastRead;
        var radar = _radar.LastRead;
        var last = by switch
        {
            NoticingSensors.MotionSensor => motion,
            NoticingSensors.Radar => radar,
            _ => motion.Steady >= radar.Steady ? motion : radar
        };
        return new Notice.CantHear(last.Time, by);
    }

    /// <summary>How long until a silence has to be told, never below zero; none when none is left to tell.</summary>
    public TimeSpan? FindTimeLeft()
    {
        if (!Watching) return null;
        var now = Now();
        var left = _limits.Silence - now.TimeSince(_answered);
        if (left <= TimeSpan.Zero) return TimeSpan.Zero;
        if (IsListened(NoticingSensors.MotionSensor) && _motionSensor.FindTimeLeft(now) is { } motion && motion < left)
            left = motion;
        if (IsListened(NoticingSensors.Radar) && _radar.FindTimeLeft(now) is { } radar && radar < left)
            left = radar;
        return left;
    }

    /// <summary>Whether the Eye has this sensor.</summary>
    private bool IsListened(NoticingSensors sensor) => _listened.HasFlag(sensor);

    /// <summary>What an answer says of this sensor; nothing of one the Eye hasn't got.</summary>
    private bool? Heed(NoticingSensors sensor, bool? half) => IsListened(sensor) ? half : null;

    /// <summary>What a new yes is worth, by one sensor or both: a movement, or a name for the one before.</summary>
    /// <param name="by">The sensors with a new yes.</param>
    /// <param name="fromTheStart">Those of them that said it in their very first reading.</param>
    /// <param name="now">This moment.</param>
    private IReadOnlyList<Notice> PlaceYes(NoticingSensors by, NoticingSensors fromTheStart, SensorWatch.Moment now)
    {
        if (by is NoticingSensors.None) return [];

        var isFromTheStart = by == fromTheStart;
        // Only the sensor that isn't in the movement yet can join it. The same one once more saw something new.
        var isTheOther = _movementBy is not NoticingSensors.None && (_movementBy & by) is NoticingSensors.None;
        if (isTheOther && now.TimeSince(_movementBegan) <= _limits.Together)
        {
            _movementBy |= by;
            return [new Notice.Joined(_movementBegan.Time, by) { IsFromTheStart = isFromTheStart }];
        }

        _movementBegan = now;
        _movementBy = by;
        return [new Notice.Movement(now.Time, by) { IsFromTheStart = isFromTheStart }];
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
