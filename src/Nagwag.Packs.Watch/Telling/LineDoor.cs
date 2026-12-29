using Nagwag.Packs.Watch.Telling.Kinds;
using Nagwag.Packs.Watch.Telling.Sightings;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using static Nagwag.Packs.Watch.Telling.Kinds.NewsRule;

namespace Nagwag.Packs.Watch.Telling;

/// <summary>Decides what the chat tells now, and gathers what can wait for a message.</summary>
public sealed class LineDoor
{
    private readonly LineLimits _limits;
    private readonly TimeProvider _clock;
    private readonly Lock _gate = new();
    private readonly long _start;
    private readonly Dictionary<Subject, GatheredNews.Waiting> _subjects;
    private readonly SeenMovements _movements;
    private readonly SensorHearing _hearing;
    private TimeSpan _nextMessage;
    private bool _ended;
    private bool _listeningEnded;
    private bool _quiet;

    /// <summary>A door that has told nothing yet.</summary>
    public LineDoor(LineLimits limits, TimeProvider clock)
    {
        _limits = limits;
        _clock = clock;
        _start = clock.GetTimestamp();
        _subjects = Enum.GetValues<Subject>()
            .ToDictionary(subject => subject, subject => new GatheredNews.Waiting(subject, limits));
        _movements = new SeenMovements(limits, _subjects);
        _hearing = new SensorHearing(_subjects);
    }

    /// <summary>How many lines the motion sensor has to spend.</summary>
    public int MotionInHand
    {
        get
        {
            lock (_gate) return _movements.MotionInHand(Now);
        }
    }

    /// <summary>How many lines the radar has to spend.</summary>
    public int RadarInHand
    {
        get
        {
            lock (_gate) return _movements.RadarInHand(Now);
        }
    }

    /// <summary>Whether time alone brings a message now.</summary>
    public bool IsDue
    {
        get
        {
            lock (_gate) return !_ended && IsDueAt(Now);
        }
    }

    /// <summary>
    /// What stops us noticing anything, as the kind of news that says so: the Eye, both its sensors, or its only one.
    /// </summary>
    public EyeNews? CantHear
    {
        get
        {
            lock (_gate)
            {
                if (_subjects[Subject.Eye].Ongoing) return EyeLost;
                var (motion, radar) = (_subjects[Subject.MotionLost], _subjects[Subject.RadarLost]);
                if (motion.Ongoing && radar.Ongoing) return BothLost;
                if (motion is { Ongoing: true, Now: OnlyMotionLost }) return OnlyMotionLost;
                return radar is { Ongoing: true, Now: OnlyRadarLost } ? OnlyRadarLost : null;
            }
        }
    }

    /// <summary>Takes news before a message due at the same instant. With no news it checks the time.</summary>
    /// <param name="news">What happened, or nothing but time.</param>
    /// <param name="held">
    /// Whether the last text still waits for the screen. What was in it then comes back in one message with the rest.
    /// </param>
    public (News? Line, GatheredNews? Message) Take(News? news = null, bool held = false)
    {
        lock (_gate)
        {
            if (_ended) return default;
            var now = PassTime();

            if (_listeningEnded && news is not null && !news.IsPhoto && news.Kind != AnotherEye) return default;
            // A text that waits stays as it is until there is more to put in it.
            if (held && news is null && !IsDueAt(now)) return default;
            Settle(held, now);
            if (news is { ComesLast: true })
            {
                var message = Gather(now, everything: true);
                if (news.Kind == AnotherEye) _ended = true;
                else _listeningEnded = true;
                return (news, message);
            }

            var line = news is null ? null : Accept(news, now, held);
            return (line, Gather(now, everything: held));
        }
    }

    /// <summary>
    /// What was new in the last message, for when the text it was to take the place of had just been shown.
    /// </summary>
    public GatheredNews? Rest()
    {
        lock (_gate)
        {
            var now = Now;
            foreach (var subject in _subjects.Values) subject.KeepTheNew(now);
            return Gather(now, everything: true);
        }
    }

    /// <summary>
    /// Takes every movement that began in this stretch out of what waits, since the person has read of it meanwhile.
    /// </summary>
    public void Withdraw(DateTimeOffset from, DateTimeOffset until)
    {
        lock (_gate)
        {
            // A failed photo waits under a movement's time too, and the person has not heard of that.
            foreach (var subject in _subjects.Values)
                subject.Remove(news => news.Kind is MotionNoticed or RadarNoticed or BothNoticed &&
                                       news.When >= from && (news.LastAt ?? news.When) <= until);
        }
    }

    /// <summary>Stops ordinary lines and drops what was waiting for them.</summary>
    /// <param name="held">Whether the last text still waits for the screen, which is then dropped as well.</param>
    public (IReadOnlyList<News> Lines, GatheredNews? Message) Quiet(bool held = false) => SetQuiet(true, held);

    /// <summary>Resumes ordinary lines and says which sensors can be heard now.</summary>
    public (IReadOnlyList<News> Lines, GatheredNews? Message) Listen() => SetQuiet(false, held: false);

    /// <summary>Gives the request its turn before a message due at the same instant.</summary>
    private (IReadOnlyList<News> Lines, GatheredNews? Message) SetQuiet(bool quiet, bool held)
    {
        lock (_gate)
        {
            if (_ended) return ([], null);
            var now = PassTime();
            Settle(held, now);
            if (_quiet == quiet) return ([], Gather(now, everything: held));
            _quiet = quiet;
            if (quiet)
            {
                foreach (var subject in _subjects.Values) subject.Hush();
                _movements.Hush();
                return ([], Gather(now, everything: held));
            }

            IReadOnlyList<News> lines = _listeningEnded ? [] : _hearing.Resume(now);
            return (lines, Gather(now));
        }
    }

    /// <summary>The steady time since this door was made.</summary>
    private TimeSpan Now => _clock.GetElapsedTime(_start);

    /// <summary>Ends runs that have been quiet long enough before taking the next piece of news.</summary>
    private TimeSpan PassTime()
    {
        var now = Now;
        foreach (var subject in _subjects.Values) subject.PassTime(now);
        return now;
    }

    /// <summary>Takes back what was in the last text while it still waits, or else knows it as told.</summary>
    private void Settle(bool held, TimeSpan now)
    {
        foreach (var subject in _subjects.Values)
        {
            if (held) subject.TakeBack(now);
            else subject.Shown();
        }
    }

    /// <summary>Delivers one line or leaves the news with its subject.</summary>
    private News? Accept(News news, TimeSpan now, bool held)
    {
        if (news.Kind is MotionNoticed or RadarNoticed or BothNoticed)
            return _movements.Notice(news, now, held, _quiet);

        if (news.IsPhoto) return _quiet ? null : _movements.Photo(news, now, held);

        return _hearing.Take(news, now, _quiet, held);
    }

    /// <summary>Whether something waited long enough, and the last message is long enough ago.</summary>
    private bool IsDueAt(TimeSpan now) =>
        now >= _nextMessage && _subjects.Values.Any(subject => subject.Due(now));

    /// <summary>Gathers all waiting subjects when one is due or a last line is about to come.</summary>
    private GatheredNews? Gather(TimeSpan now, bool everything = false)
    {
        if (!everything && !IsDueAt(now)) return null;
        var entries = _subjects.OrderBy(pair => pair.Key)
            .Where(pair => pair.Value.HasNews)
            .Select(pair => pair.Value.Gather(now))
            .ToArray();
        if (entries.Length == 0) return null;
        _nextMessage = now + _limits.GatherAfter;
        if (entries.Any(entry => entry.About == Subject.BothLost)) _hearing.ToldTogether();
        return new GatheredNews(entries);
    }
}
