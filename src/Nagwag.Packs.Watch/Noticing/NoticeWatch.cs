namespace Nagwag.Packs.Watch.Noticing;

/// <summary>
/// Makes notices of the answers about the motion sensor, by when each comes. It asks nothing itself, and serves one
/// caller at a time.
/// </summary>
internal sealed class NoticeWatch
{
    private readonly ListeningLimits _limits;
    private readonly TimeProvider _clock;

    // The last reading, and the last sign of the Eye, which a refusal is too. Before there is one, the start counts.
    private Moment _read;
    private Moment _heard;
    private bool _moving;
    private bool _toldSilence;

    /// <summary>A watch that starts now, and has heard nothing yet.</summary>
    public NoticeWatch(ListeningLimits limits, TimeProvider clock)
    {
        _limits = limits;
        _clock = clock;
        _read = _heard = Now();
    }

    /// <summary>What this answer, which came just now, is worth telling; often nothing.</summary>
    public IReadOnlyList<Notice> Take(HeatAnswer answer) => answer switch
    {
        HeatAnswer.Movement => Read(moving: true),
        HeatAnswer.Still => Read(moving: false),
        HeatAnswer.Refused => HearNoReading(),
        _ => Look()
    };

    /// <summary>Tells that nothing is heard, once, when that has lasted long enough by now.</summary>
    public IReadOnlyList<Notice> Look()
    {
        if (_toldSilence || TimeSince(_heard) < _limits.Silence) return [];

        _toldSilence = true;
        return [new Notice.CantHear(_heard.Time)];
    }

    /// <summary>How long until a silence has to be told, never below zero; none once it has been told.</summary>
    public TimeSpan? FindTimeLeft()
    {
        if (_toldSilence) return null;

        var left = _limits.Silence - TimeSince(_heard);
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    /// <summary>A reading: it ends a gap and a silence, and may be a new movement.</summary>
    private List<Notice> Read(bool moving)
    {
        var now = Now();
        var without = TimeSince(_read);
        List<Notice> notices = [];
        if (without > _limits.Gap) notices.Add(new Notice.Gap(_read.Time, now.Time));
        if (_toldSilence) notices.Add(new Notice.HeardAgain(now.Time));

        // A yes after a yes is the same movement, unless the earlier one is too old to know that by.
        var wasMoving = _moving && without < _limits.Silence;
        if (moving && !wasMoving) notices.Add(new Notice.Movement(now.Time));

        _read = _heard = now;
        _moving = moving;
        _toldSilence = false;
        return notices;
    }

    /// <summary>A refusal: the Eye is there, but nothing is known of its sensor.</summary>
    private IReadOnlyList<Notice> HearNoReading()
    {
        _heard = Now();
        return [];
    }

    /// <summary>How long ago this was, by the steady clock.</summary>
    private TimeSpan TimeSince(Moment moment) => _clock.GetElapsedTime(moment.Steady);

    /// <summary>This moment, by both clocks.</summary>
    private Moment Now() => new(_clock.GetUtcNow(), _clock.GetTimestamp());

    /// <summary>
    /// One moment: its time in UTC, to tell a person, and the steady clock's, to measure from. The computer may set the
    /// first one right at any time.
    /// </summary>
    private readonly record struct Moment(DateTimeOffset Time, long Steady);
}
