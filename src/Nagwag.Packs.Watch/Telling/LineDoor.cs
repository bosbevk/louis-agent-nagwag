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
    private TimeSpan _nextMessage;
    private bool _ended;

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
    public (News? Line, GatheredNews? Message) Take(News? news = null, bool quiet = false)
    {
        lock (_gate)
        {
            if (_ended) return default;
            var now = clock.GetElapsedTime(_start);
            foreach (var subject in _subjects.Values)
            {
                subject.PassTime(now);
                if (quiet) subject.Hush();
            }

            if (news?.Kind == AnotherEye)
            {
                _ended = true;
                return (news, null);
            }

            var line = news is null ? null : Accept(news, now, quiet);
            return (line, Gather(now));
        }
    }

    /// <summary>Delivers one line or leaves the news with its subject.</summary>
    private News? Accept(News news, TimeSpan now, bool quiet)
    {
        var rule = news.Rule;
        var walk = news.Movement is { } movement ? _walks.GetOrCreateValue(movement) : new Sighting();
        if (news.Kind is MotionNoticed or RadarNoticed or BothNoticed)
            return Notice(news, walk, now, quiet);

        if (news.Kind == PhotoOpened || rule.About == Subject.Photos)
        {
            bool mayCount = !walk.HadPhoto && Withdraw(news, walk);
            walk.Finished = true;
            walk.HadPhoto = true;
            if (quiet) return null;
            if (news.Kind == PhotoOpened) return news with { When = walk.First?.When ?? news.When };
            return _subjects[Subject.Photos].Tell(news, now, mayCount) ? news : null;
        }

        var subject = _subjects[rule.About!.Value];
        if (quiet && rule.QuietStops && !subject.EndsALine(news.Kind)) return null;
        return subject.Tell(news, now, true) ? news : null;
    }

    /// <summary>A sighting tells one movement once, even when a second sensor joins it later.</summary>
    private News? Notice(News news, Sighting walk, TimeSpan now, bool quiet)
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

        if (quiet || walk.Finished) return null;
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

    /// <summary>The first subject due brings every other waiting one with it, in speaking order.</summary>
    private GatheredNews? Gather(TimeSpan now)
    {
        if (now < _nextMessage || !_subjects.Values.Any(subject => subject.Due(now))) return null;
        _nextMessage = now + limits.GatherAfter;
        var entries = _subjects.OrderBy(pair => pair.Key)
            .Where(pair => pair.Value.HasNews)
            .Select(pair => pair.Value.Gather(now))
            .ToArray();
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
