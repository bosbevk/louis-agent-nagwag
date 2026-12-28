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
    public News? Take(News news, TimeSpan now, bool quiet)
    {
        var kind = news.Kind switch
        {
            MotionLost when _radar.Ongoing => BothLost,
            RadarLost when _motion.Ongoing => BothLost,
            MotionHeard when _both.Ongoing => _radar.Ongoing ? MotionHeardFirst : BothHeard,
            RadarHeard when _both.Ongoing => _motion.Ongoing ? RadarHeardFirst : BothHeard,
            _ => news.Kind
        };
        if (kind != news.Kind) news = news with { Kind = kind };
        var subject = subjects[news.Rule.About!.Value];
        if (quiet && news.Rule.QuietStops)
        {
            subject.Hear(news);
            return null;
        }

        bool line = subject.Tell(news, now);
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

    /// <summary>Only individual troubles went quiet. The pair's news kept coming.</summary>
    public IReadOnlyList<News> Resume(TimeSpan now)
    {
        if (_both.Ongoing) return [];
        var lines = new List<News>();
        if (_motion.Resume(now) is { } motion) lines.Add(motion);
        if (_radar.Resume(now) is { } radar) lines.Add(radar);
        return lines;
    }
}
