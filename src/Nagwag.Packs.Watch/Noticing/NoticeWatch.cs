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
    private Moment _movementBegan;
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
    private IReadOnlyList<Notice> PlaceYes(NoticingSensors by, Moment now)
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
    private Moment Now() => new(_clock.GetUtcNow(), _clock.GetElapsedTime(_start));

    /// <summary>
    /// One moment: its time in UTC, to tell a person, and the steady clock's, to measure from. The computer may set the
    /// first one right at any time.
    /// </summary>
    private readonly record struct Moment(DateTimeOffset Time, TimeSpan Steady)
    {
        /// <summary>How long ago the earlier moment was.</summary>
        public TimeSpan TimeSince(Moment earlier) => Steady - earlier.Steady;
    }

    /// <summary>What one reading of one sensor is worth. With no reading there is nothing in it.</summary>
    private readonly record struct Reading(Notice? Gap, Notice? HeardAgain, NoticingSensors NewYesBy);

    /// <summary>One sensor's last reading and last yes, whatever the other one says, and its silence.</summary>
    private sealed class SensorWatch(NoticingSensors sensor, ListeningLimits limits, Moment start)
    {
        // The last reading, and the last sign of the Eye, which a refusal is too. Until there is one, it is the start.
        private Moment _read = start;
        private Moment _heard = start;
        private Moment? _lastYes;
        private bool _saysYes;
        private bool _toldSilence;

        /// <summary>Whether there was ever a reading of it.</summary>
        public bool WasRead { get; private set; }

        /// <summary>A refusal: the Eye is there, but nothing is known of its sensor.</summary>
        public void HearTheEye(Moment now) => _heard = now;

        /// <summary>Takes its half of an answer: a reading ends a gap and a silence, and may be a new yes.</summary>
        public Reading Read(bool? half, Moment now)
        {
            if (half is not { } saysYes) return default;

            var without = now.TimeSince(_read);
            var gap = without > limits.Gap ? new Notice.Gap(_read.Time, now.Time, sensor) : null;
            var heardAgain = _toldSilence ? new Notice.HeardAgain(now.Time, sensor) : null;

            // After so long nobody knows what happened in between, so nothing from before counts.
            if (without >= limits.Silence) (_saysYes, _lastYes) = (false, null);
            var isNew = saysYes && !_saysYes && !IsTooSoon(now);

            _read = _heard = now;
            WasRead = true;
            _saysYes = saysYes;
            if (saysYes) _lastYes = now;
            _toldSilence = false;
            return new Reading(gap, heardAgain, isNew ? sensor : NoticingSensors.None);
        }

        /// <summary>Tells that it can't be heard, once, when that has lasted long enough by now.</summary>
        public Notice? TellSilence(Moment now)
        {
            if (FindTimeLeft(now) != TimeSpan.Zero) return null;

            _toldSilence = true;
            return new Notice.CantHear(_read.Time, sensor);
        }

        /// <summary>How long until its silence has to be told, never below zero; none once it has been told.</summary>
        public TimeSpan? FindTimeLeft(Moment now)
        {
            if (_toldSilence) return null;

            var left = limits.Silence - now.TimeSince(_heard);
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }

        /// <summary>
        /// Whether a yes now still belongs to the one before. The radar says no now and then to what is still there.
        /// </summary>
        private bool IsTooSoon(Moment now) =>
            sensor is NoticingSensors.Radar && _lastYes is { } yes && now.TimeSince(yes) < limits.RadarQuiet;
    }
}
