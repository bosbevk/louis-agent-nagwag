using System.Runtime.CompilerServices;
using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using static Nagwag.Packs.Watch.Telling.Kinds.NewsRule;

namespace Nagwag.Packs.Watch.Telling.Sightings;

/// <summary>Tells each movement once, whichever sensor saw it first and whatever became of its photo.</summary>
internal sealed class SeenMovements(LineLimits limits, IReadOnlyDictionary<Subject, GatheredNews.Waiting> subjects)
{
    private readonly SensorBucket _motion = new(limits);
    private readonly SensorBucket _radar = new(limits);
    private readonly ConditionalWeakTable<News.Walk, Sighting> _walks = new();

    /// <summary>How many lines the motion sensor has to spend.</summary>
    public int MotionInHand(TimeSpan now) => _motion.InHand(now);

    /// <summary>How many lines the radar has to spend.</summary>
    public int RadarInHand(TimeSpan now) => _radar.InHand(now);

    /// <summary>What was seen before quiet gets no second line after it.</summary>
    public void Hush()
    {
        foreach (var walk in _walks) (walk.Value.Finished, walk.Value.Named) = (true, null);
    }

    /// <summary>A sighting tells one movement once, even when a second sensor joins it later.</summary>
    /// <param name="news">Who noticed something.</param>
    /// <param name="now">The steady time.</param>
    /// <param name="counts">Whether it may only be counted, since the last text still waits.</param>
    /// <param name="quiet">Whether the person asked for quiet.</param>
    public News? Notice(News news, TimeSpan now, bool counts, bool quiet)
    {
        var walk = SightingOf(news);
        if (news.Kind is MotionNoticed or BothNoticed)
        {
            _motion.Notice(now);
            subjects[Subject.Motion].Notice(now);
        }

        if (news.Kind is RadarNoticed or BothNoticed)
        {
            _radar.Notice(now);
            subjects[Subject.Radar].Notice(now);
        }

        if (quiet)
        {
            walk.First ??= news;
            walk.Finished = true;
        }

        if (walk.Finished) return quiet ? null : Also(news, walk);
        if (walk.First is { } first) return Join(first, news, walk, now, counts);

        walk.First = news;
        walk.Began = now;
        walk.Count = subjects[news.Rule.About!.Value];
        // A visit's first line is owed even when the sensor has none left, so it never waits to be gathered.
        if (!counts && (Spend(news.Kind, now) || news.OpensVisit))
        {
            walk.Finished = true;
            walk.Count.Give(news, now);
            walk.Named = news.Kind == BothNoticed ? null : news.Kind;
            return news;
        }

        walk.Count.Count(news, now);
        return null;
    }

    /// <summary>A counted failure leaves a shared sighting under both sensors until a line tells it.</summary>
    public News? Photo(News news, TimeSpan now, bool counts)
    {
        var walk = SightingOf(news);
        bool opened = news.Kind == PhotoOpened;
        if (!opened && walk.HadPhoto) return null;
        walk.HadPhoto = true;
        bool line = opened || subjects[Subject.Photos].Tell(news, now, counts);
        bool shared = walk.Count == subjects[Subject.Both];
        if (!line && shared) return null;
        // Should the line never come out, the failure is only counted after all, and both keep their movement.
        if (Withdraw(news, walk) && shared && !opened)
            walk.Count!.Give(walk.First! with { Kind = BothNoticed }, walk.Began);
        walk.Finished = true;
        return line ? news : null;
    }

    /// <summary>Finds the same sighting for both sensors and the photo they share.</summary>
    private Sighting SightingOf(News news) =>
        news.Movement is { } movement ? _walks.GetOrCreateValue(movement) : new Sighting();

    /// <summary>The second sensor saw it too, so it is told as seen by both or by that one.</summary>
    private News? Join(News first, News news, Sighting walk, TimeSpan now, bool counts)
    {
        if (first.Kind == news.Kind || first.Kind == BothNoticed) return null;
        walk.Finished = true;
        var second = first.Kind == MotionNoticed ? RadarNoticed : MotionNoticed;
        bool waiting = Withdraw(news, walk);
        if (!counts && Spend(second, now))
        {
            var line = news with { Kind = second, When = first.When };
            walk.Count = subjects[line.Rule.About!.Value];
            walk.Count.Give(line, now);
            return line;
        }

        if (!waiting) return null;
        walk.Count = subjects[Subject.Both];
        walk.Count.Count(first with { Kind = BothNoticed }, walk.Began);
        return null;
    }

    /// <summary>
    /// The line that was given names one sensor, so the other is said once after it, at no cost of a sensor's lines.
    /// </summary>
    private static News? Also(News news, Sighting walk)
    {
        var isTheOther = walk.Named is { } named && news.Kind != named && news.Kind != BothNoticed;
        if (!isTheOther) return null;

        walk.Named = null;
        return news with { IsAlso = true };
    }

    /// <summary>A movement already in a message can still have a line but can never join a second count.</summary>
    private static bool Withdraw(News news, Sighting walk) =>
        walk.Count is null ? walk.First is null : walk.Count.Remove(one => one.Movement == news.Movement);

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

    /// <summary>What happened to the first sighting, kept only while someone still holds the movement.</summary>
    private sealed class Sighting
    {
        public News? First { get; set; }
        public TimeSpan Began { get; set; }
        public GatheredNews.Waiting? Count { get; set; }
        public bool HadPhoto { get; set; }
        public bool Finished { get; set; }

        /// <summary>The one sensor its given line names, while the other hasn't been said.</summary>
        public EyeNews? Named { get; set; }
    }
}
