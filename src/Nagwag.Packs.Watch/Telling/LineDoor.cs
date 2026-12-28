using System.Runtime.CompilerServices;
using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using static Nagwag.Packs.Watch.Telling.Kinds.NewsRule;

namespace Nagwag.Packs.Watch.Telling;

/// <summary>Decides what the chat tells now, and gathers what can wait for a message.</summary>
public sealed class LineDoor(LineLimits limits, TimeProvider clock)
{
    private readonly Lock _gate = new();
    private readonly long _start = clock.GetTimestamp();
    private readonly SensorBucket _motion = new(limits);
    private readonly SensorBucket _radar = new(limits);
    private readonly Dictionary<Subject, GatheredNews.Waiting> _subjects = Enum.GetValues<Subject>()
        .ToDictionary(subject => subject, subject => new GatheredNews.Waiting(subject, limits));
    private readonly ConditionalWeakTable<News.Walk, Sighting> _walks = new();
    private SensorHearing? _hearing;
    private TimeSpan _nextMessage;
    private bool _ended;
    private bool _listeningEnded;
    private bool _quiet;

    /// <summary>How many lines the motion sensor has to spend.</summary>
    public int MotionInHand
    {
        get
        {
            lock (_gate) return _motion.InHand(clock.GetElapsedTime(_start));
        }
    }

    /// <summary>How many lines the radar has to spend.</summary>
    public int RadarInHand
    {
        get
        {
            lock (_gate) return _radar.InHand(clock.GetElapsedTime(_start));
        }
    }

    /// <summary>Takes news before a message due at the same instant. With no news it checks the time.</summary>
    public (News? Line, GatheredNews? Message) Take(News? news = null)
    {
        lock (_gate)
        {
            if (_ended) return default;
            var now = PassTime();

            if (_listeningEnded && news is not null && !news.IsPhoto && news.Kind != AnotherEye) return default;
            if (news is { ComesLast: true })
            {
                var message = Gather(now, everything: true);
                if (news.Kind == AnotherEye) _ended = true;
                else _listeningEnded = true;
                return (news, message);
            }

            var line = news is null ? null : Accept(news, now);
            return (line, Gather(now));
        }
    }

    /// <summary>Stops ordinary lines and drops what was waiting for them.</summary>
    public (IReadOnlyList<News> Lines, GatheredNews? Message) Quiet() => SetQuiet(true);

    /// <summary>Resumes ordinary lines and says which sensors can be heard now.</summary>
    public (IReadOnlyList<News> Lines, GatheredNews? Message) Listen() => SetQuiet(false);

    /// <summary>Gives the request its turn before a message due at the same instant.</summary>
    private (IReadOnlyList<News> Lines, GatheredNews? Message) SetQuiet(bool quiet)
    {
        lock (_gate)
        {
            if (_ended) return ([], null);
            var now = PassTime();
            if (_quiet == quiet) return ([], Gather(now));
            _quiet = quiet;
            if (quiet)
            {
                foreach (var subject in _subjects.Values) subject.Hush();
                foreach (var walk in _walks) walk.Value.Finished = true;
                return ([], Gather(now));
            }

            IReadOnlyList<News> lines = _listeningEnded ? [] : Hearing.Resume(now);
            return (lines, Gather(now));
        }
    }

    /// <summary>Ends runs that have been quiet long enough before taking the next piece of news.</summary>
    private TimeSpan PassTime()
    {
        var now = clock.GetElapsedTime(_start);
        foreach (var subject in _subjects.Values) subject.PassTime(now);
        return now;
    }

    private SensorHearing Hearing => _hearing ??= new SensorHearing(_subjects);

    /// <summary>Delivers one line or leaves the news with its subject.</summary>
    private News? Accept(News news, TimeSpan now)
    {
        if (news.Kind is MotionNoticed or RadarNoticed or BothNoticed)
            return Notice(news, SightingOf(news), now);

        if (news.IsPhoto) return Photo(news, SightingOf(news), now);

        return Hearing.Take(news, now, _quiet);
    }

    /// <summary>Finds the same sighting for both sensors and the photo they share.</summary>
    private Sighting SightingOf(News news) =>
        news.Movement is { } movement ? _walks.GetOrCreateValue(movement) : new Sighting();

    /// <summary>A counted failure leaves a shared sighting under both sensors until a line tells it.</summary>
    private News? Photo(News news, Sighting walk, TimeSpan now)
    {
        bool opened = news.Kind == PhotoOpened;
        if (_quiet || (!opened && walk.HadPhoto)) return null;
        walk.HadPhoto = true;
        bool line = opened || _subjects[Subject.Photos].Tell(news, now);
        if (!line && walk.Count == _subjects[Subject.Both]) return null;
        Withdraw(news, walk);
        walk.Finished = true;
        return line ? news : null;
    }

    /// <summary>A sighting tells one movement once, even when a second sensor joins it later.</summary>
    private News? Notice(News news, Sighting walk, TimeSpan now)
    {
        if (news.Kind is MotionNoticed or BothNoticed)
        {
            _motion.Notice(now);
            _subjects[Subject.Motion].Notice(now);
        }

        if (news.Kind is RadarNoticed or BothNoticed)
        {
            _radar.Notice(now);
            _subjects[Subject.Radar].Notice(now);
        }

        if (_quiet)
        {
            walk.First ??= news;
            walk.Finished = true;
        }

        if (walk.Finished) return null;
        if (walk.First is { } first)
        {
            if (first.Kind == news.Kind || first.Kind == BothNoticed) return null;
            walk.Finished = true;
            var second = first.Kind == MotionNoticed ? RadarNoticed : MotionNoticed;
            bool waiting = Withdraw(news, walk);
            if (Spend(second, now)) return news with { Kind = second, When = first.When };
            if (waiting)
            {
                walk.Count = _subjects[Subject.Both];
                walk.Count.Count(first with { Kind = BothNoticed }, walk.Began);
            }

            return null;
        }

        walk.First = news;
        walk.Began = now;
        if (Spend(news.Kind, now))
        {
            walk.Finished = true;
            return news;
        }

        walk.Count = _subjects[news.Rule.About!.Value];
        walk.Count.Count(news, now);
        return null;
    }

    /// <summary>A movement already in a message can still have a line but can never join a second count.</summary>
    private static bool Withdraw(News news, Sighting walk)
    {
        if (walk.Count is null) return walk.First is null;
        return walk.Count.Remove(news.Movement!);
    }

    /// <summary>The motion sensor pays first when both are named, and both then wait before another line.</summary>
    private bool Spend(EyeNews kind, TimeSpan now)
    {
        if (kind == MotionNoticed) return _motion.TryTake(now);
        if (kind == RadarNoticed) return _radar.TryTake(now);
        if (!_motion.TryTake(now) && !_radar.TryTake(now)) return false;
        _motion.Named(now);
        _radar.Named(now);
        return true;
    }

    /// <summary>Gathers all waiting subjects when one is due or a last line is about to come.</summary>
    private GatheredNews? Gather(TimeSpan now, bool everything = false)
    {
        if (!everything && (now < _nextMessage || !_subjects.Values.Any(subject => subject.Due(now)))) return null;
        var entries = _subjects.OrderBy(pair => pair.Key)
            .Where(pair => pair.Value.HasNews)
            .Select(pair => pair.Value.Gather(now))
            .ToArray();
        if (entries.Length == 0) return null;
        _nextMessage = now + limits.GatherAfter;
        if (entries.Any(entry => entry.About == Subject.BothLost)) Hearing.ToldTogether();
        return new GatheredNews(entries);
    }

    /// <summary>What happened to the first sighting, kept only while someone still holds the movement.</summary>
    private sealed class Sighting
    {
        public News? First { get; set; }
        public TimeSpan Began { get; set; }
        public GatheredNews.Waiting? Count { get; set; }
        public bool HadPhoto { get; set; }
        public bool Finished { get; set; }
    }
}
