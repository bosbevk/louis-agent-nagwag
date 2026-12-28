using System.Globalization;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Counts;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Sensors;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Spans;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;
using static LouisAgent.Abstractions.Messages.MessageText;
using static Nagwag.Bench.Cli.Telling.NewsWords;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using Link = Nagwag.Bench.Cli.Messages.Eye.LinkUserText;
using Movement = Nagwag.Bench.Cli.Messages.Eye.MovementUserText;
using Subject = Nagwag.Packs.Watch.Telling.Kinds.NewsRule.Subject;

namespace Nagwag.Bench.Cli.Telling;

/// <summary>One sentence of a message, by what was counted and how it stands now.</summary>
internal static class CountedWords
{
    /// <summary>
    /// A change alone has no time of its own. A count starts at its oldest occurrence, and one of movements also
    /// names its newest.
    /// </summary>
    public static string Sentence(GatheredNews.Entry entry, string? since, string? until)
    {
        if (entry.Count == 0) return Change(entry.Now);
        if (entry.Count < 0 || since is null) throw new InvalidOperationException();

        string count = entry.Count.ToString(CultureInfo.InvariantCulture);
        if (entry.About == Subject.Photos)
        {
            var photos = new CountHoles(count, since);
            return Format(Movement.Photos, photos);
        }

        if (entry.Count == 1) return Once(entry.Now, since);

        var isSpan = until is not null && until != since;
        return isSpan && entry.Now is MotionNoticed or RadarNoticed or BothNoticed
            ? Spanning(entry.Now, count, since, until!)
            : Several(entry.Now, count, since);
    }

    /// <summary>Several movements with the clock showing a time for the first and another for the last.</summary>
    private static string Spanning(EyeNews kind, string count, string since, string until)
    {
        if (kind is BothNoticed)
        {
            var both = new CountSpanHoles(count, since, until);
            return Format(Movement.BothSeveralTimesUntil, both);
        }

        var sensor = new SensorSpanHoles(Sensor(kind), count, since, until);
        return Format(Movement.SeveralTimesUntil, sensor);
    }

    /// <summary>What changed after the last count was told, without a new loss.</summary>
    private static string Change(EyeNews kind)
    {
        switch (kind)
        {
            case EyeLost:
                return StillLost(Format(Link.Eye));
            case BothLost:
                return StillLost(Format(Link.EitherSensor));
            case MotionLost or RadarLost or OnlyMotionLost or OnlyRadarLost:
                return StillLost(Sensor(kind));
            case EyeHeard:
                return Format(Link.EyeHeard);
            case BothHeard:
                return Format(Link.HeardBoth);
            case MotionHeardFirst or RadarHeardFirst:
                var first = new FirstHeardHoles(Sensor(kind), Other(kind));
                return Format(Link.FirstHeard, first);
            case MotionHeard or RadarHeard or OnlyMotionHeard or OnlyRadarHeard:
                var heard = new SensorHoles(Sensor(kind));
                return Format(Link.HeardSensor, heard);
            default:
                throw new InvalidOperationException();
        }
    }

    /// <summary>What still cannot be heard when no fresh loss is waiting.</summary>
    private static string StillLost(string other)
    {
        var lost = new StillLostHoles(other);
        return Format(Link.StillLost, lost);
    }

    /// <summary>A single movement or loss gets its own time.</summary>
    private static string Once(EyeNews kind, string since)
    {
        var one = new SinceHoles(since);
        switch (kind)
        {
            case EyeLost:
                return Format(Link.EyeLostOnce, one);
            case EyeHeard:
                return Format(Link.EyeBackAfterOneLoss, one);
            case BothLost:
                return Format(Link.BothLostOnce, one);
            case BothHeard:
                return Format(Link.BothBackAfterOneLoss, one);
            case MotionHeardFirst or RadarHeardFirst:
                var first = new FirstHeardSinceHoles(since, Sensor(kind), Other(kind));
                return Format(Link.OneBackAfterOneLoss, first);
            case BothNoticed:
                return Format(Movement.BothOnce, one);
        }

        var sensor = new SensorSinceHoles(Sensor(kind), since);
        return kind switch
        {
            MotionLost or RadarLost or OnlyMotionLost or OnlyRadarLost => Format(Link.SensorLostOnce, sensor),
            MotionHeard or RadarHeard or OnlyMotionHeard or OnlyRadarHeard =>
                Format(Link.SensorBackAfterOneLoss, sensor),
            MotionNoticed or RadarNoticed => Format(Movement.Once, sensor),
            _ => throw new InvalidOperationException()
        };
    }

    /// <summary>Several movements or losses share one count and the time of the first.</summary>
    private static string Several(EyeNews kind, string count, string since)
    {
        var several = new CountHoles(count, since);
        switch (kind)
        {
            case EyeLost:
                return Format(Link.EyeLostSeveralTimes, several);
            case EyeHeard:
                return Format(Link.EyeBackAfterSeveralLosses, several);
            case BothLost:
                return Format(Link.BothLostSeveralTimes, several);
            case BothHeard:
                return Format(Link.BothBackAfterSeveralLosses, several);
            case MotionHeardFirst or RadarHeardFirst:
                var first = new FirstHeardCountHoles(count, since, Sensor(kind), Other(kind));
                return Format(Link.OneBackAfterSeveralLosses, first);
            case BothNoticed:
                return Format(Movement.BothSeveralTimes, several);
        }

        var sensor = new SensorCountHoles(Sensor(kind), count, since);
        return kind switch
        {
            MotionLost or RadarLost or OnlyMotionLost or OnlyRadarLost => Format(Link.SensorLostSeveralTimes, sensor),
            MotionHeard or RadarHeard or OnlyMotionHeard or OnlyRadarHeard =>
                Format(Link.SensorBackAfterSeveralLosses, sensor),
            MotionNoticed or RadarNoticed => Format(Movement.SeveralTimes, sensor),
            _ => throw new InvalidOperationException()
        };
    }
}
