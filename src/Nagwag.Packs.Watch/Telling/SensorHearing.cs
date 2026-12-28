using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using static Nagwag.Packs.Watch.Telling.Kinds.NewsRule;

namespace Nagwag.Packs.Watch.Telling;

/// <summary>Keeps what we know about each sensor in step with what we tell about the pair.</summary>
internal sealed class SensorHearing(IReadOnlyDictionary<Subject, GatheredNews.Waiting> subjects)
{
    private readonly GatheredNews.Waiting _motion = subjects[Subject.MotionLost];
    private readonly GatheredNews.Waiting _radar = subjects[Subject.RadarLost];
    private readonly GatheredNews.Waiting _both = subjects[Subject.BothLost];

    /// <summary>A change to one sensor can leave us with neither, or bring the pair back.</summary>
    /// <param name="news">What the listening heard of one sensor or of the Eye.</param>
    /// <param name="now">The steady time.</param>
    /// <param name="quiet">Whether the person asked for quiet.</param>
    /// <param name="counts">Whether it may only be counted, since the last text still waits.</param>
    public News? Take(News news, TimeSpan now, bool quiet, bool counts)
    {
        var kind = news.Kind switch
        {
            MotionLost when _radar.Ongoing => BothLost,
            RadarLost when _motion.Ongoing => BothLost,
            MotionHeard when _both.Ongoing => _radar.Ongoing ? MotionHeardFirst : BothHeard,
            RadarHeard when _both.Ongoing => _motion.Ongoing ? RadarHeardFirst : BothHeard,
            MotionHeard when _motion.Now == OnlyMotionLost => OnlyMotionHeard,
            RadarHeard when _radar.Now == OnlyRadarLost => OnlyRadarHeard,
            _ => news.Kind
        };
        if (kind != news.Kind) news = news with { Kind = kind };
        var subject = subjects[news.Rule.About!.Value];
        if (quiet && news.Rule.QuietStops)
        {
            subject.Hear(news);
            return null;
        }

        if (kind is MotionHeard or RadarHeard) news = news with { LostSince = subject.LostSince };
        bool line = subject.Tell(news, now, counts);
        if (subject != _both) return line ? news : null;
        if (!_both.Ongoing && kind != BothHeard) return null;

        var motion = kind is BothHeard or MotionHeardFirst ? MotionHeard : MotionLost;
        var radar = kind is BothHeard or RadarHeardFirst ? RadarHeard : RadarLost;
        _motion.Together(news with { Kind = motion }, now);
        _radar.Together(news with { Kind = radar }, now);
        if (line) ToldTogether();
        return line ? news : null;
    }

    /// <summary>A shared line or message speaks for both sensors.</summary>
    public void ToldTogether()
    {
        _motion.Told();
        _radar.Told();
    }

    /// <summary>Listening resumes with each sensor's own news unless both are still lost.</summary>
    public IReadOnlyList<News> Resume(TimeSpan now)
    {
        if (_motion.Ongoing && _radar.Ongoing) return [];
        var lines = new List<News>();
        if (ResumeSensor(_motion, now) is { } motion) lines.Add(motion);
        if (ResumeSensor(_radar, now) is { } radar) lines.Add(radar);
        if (_both.Ongoing && lines.Count > 0) _both.Renew();
        return lines;
    }

    /// <summary>Keep the time of the loss before telling its end clears it.</summary>
    private static News? ResumeSensor(GatheredNews.Waiting sensor, TimeSpan now)
    {
        var since = sensor.LostSince;
        var line = sensor.Resume(now);
        return line is { Kind: MotionHeard or RadarHeard } ? line with { LostSince = since } : line;
    }
}
