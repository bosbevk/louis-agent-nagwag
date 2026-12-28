using System.Globalization;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Lines;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Sensors;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Spans;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;
using static LouisAgent.Abstractions.Messages.MessageText;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using Link = Nagwag.Bench.Cli.Messages.Eye.LinkUserText;
using Movement = Nagwag.Bench.Cli.Messages.Eye.MovementUserText;

namespace Nagwag.Bench.Cli.Telling;

/// <summary>Gives a line or a whole message the words and local times the person sees.</summary>
internal sealed class NewsWords(TimeProvider clock)
{
    /// <summary>At listen, a silent Eye means the chat cannot say the other sensor is still heard.</summary>
    public string Line(News news, bool eyeHeard = true)
    {
        if (news.Times > 1) return Several(news);

        var now = clock.GetLocalNow();
        string when = Time(news.When, now);
        var at = new AtHoles(when);
        switch (news.Kind)
        {
            case MotionNoticed or RadarNoticed:
                var noticed = new SensorAtHoles(when, Sensor(news.Kind));
                return Format(Movement.Noticed, noticed);
            case BothNoticed:
                return Format(Movement.BothNoticed, at);
            case EyeLost:
                return Format(Link.EyeLost, at);
            case EyeHeard:
                return Format(Link.EyeHeard);
            case MotionLost or RadarLost when eyeHeard:
                var lost = new SensorLostHoles(Time(now, now), Sensor(news.Kind), when, Other(news.Kind));
                return Format(Link.SensorLost, lost);
            case MotionLost or RadarLost or OnlyMotionLost or OnlyRadarLost:
                var only = new SensorAtHoles(when, Sensor(news.Kind));
                return Format(Link.OnlySensorLost, only);
            case MotionHeard or RadarHeard:
                return Heard(news, eyeHeard, now);
            case BothLost:
                return Format(Link.BothLost, at);
            case MotionHeardFirst or RadarHeardFirst:
                var missing = new StillLostHoles(Other(news.Kind));
                return string.Join('\n', HeardOne(news.Kind), Format(Link.StillLost, missing));
            case BothHeard:
                return Format(Link.BothHeard);
            case OnlyMotionHeard or OnlyRadarHeard:
                return HeardOne(news.Kind);
            case AnotherEye:
                return Format(Link.AnotherEye);
            case ListeningEnded:
                return Format(Link.ListeningEnded, at);
            case PhotoOpened or CutOffTwice or PhotoMissing or OpenFailed or PhotoRefused:
                var walk = news.Movement ?? throw new InvalidOperationException();
                return Photo(news.Kind, Time(walk.Began, now), when);
            default:
                throw new ArgumentOutOfRangeException(nameof(news));
        }
    }

    /// <summary>One time for the whole message, then each sentence in the order the door gave it.</summary>
    public string Message(GatheredNews message)
    {
        var now = clock.GetLocalNow();
        var sentences = message.Entries.Select(entry => CountedWords.Sentence(entry,
            entry.Since is { } since ? Time(since, now) : null,
            entry.LastAt is { } last ? Time(last, now) : null));
        var gathered = new GatheredHoles(Time(now, now), string.Join('\n', sentences));
        return Format(Movement.Gathered, gathered);
    }

    /// <summary>
    /// Several movements in one line are named by the first and the last of them. Where the clock shows one time for
    /// both, they are said as a message says them: how many, and since when.
    /// </summary>
    private string Several(News news)
    {
        var now = clock.GetLocalNow();
        var first = Time(news.When, now);
        var last = Time(news.LastAt ?? news.When, now);
        if (first == last)
            return Message(new GatheredNews([new(news.Rule.About!.Value, news.Times, news.Kind, news.When)]));

        var count = news.Times.ToString(CultureInfo.InvariantCulture);
        if (news.Kind is BothNoticed)
        {
            var both = new CountSpanHoles(count, first, last);
            return Format(Movement.BothOverSpan, both);
        }

        var sensor = new SensorSpanHoles(Sensor(news.Kind), count, first, last);
        return Format(Movement.OverSpan, sensor);
    }

    /// <summary>The date belongs only to a time outside the local day when the person sees the text.</summary>
    internal string Time(DateTimeOffset when, DateTimeOffset now) => Write(when, now, "HH:mm:ss");

    /// <summary>The same to the minute, as a person says it.</summary>
    internal string Minute(DateTimeOffset when, DateTimeOffset now) => Write(when, now, "HH:mm");

    /// <summary>Writes a time in the person's zone, with its date before it when that isn't today.</summary>
    private string Write(DateTimeOffset when, DateTimeOffset now, string time)
    {
        var local = TimeZoneInfo.ConvertTime(when, clock.LocalTimeZone);
        string pattern = local.Date == now.Date ? time : $"d MMMM {time}";
        return local.ToString(pattern, CultureInfo.InvariantCulture);
    }

    /// <summary>The sensor that moved, fell silent or came back first.</summary>
    internal static string Sensor(EyeNews kind) => Format(IsMotion(kind) ? Link.Motion : Link.Radar);

    /// <summary>The sensor the line contrasts with the one it names first.</summary>
    internal static string Other(EyeNews kind) => Format(IsMotion(kind) ? Link.Radar : Link.Motion);

    /// <summary>Whether the motion sensor is the one named by this kind of news.</summary>
    private static bool IsMotion(EyeNews kind) => kind is
        MotionNoticed or MotionLost or MotionHeard or OnlyMotionLost or OnlyMotionHeard or MotionHeardFirst;

    /// <summary>The first sensor heard again lets the Eye notice a movement.</summary>
    private static string HeardOne(EyeNews kind)
    {
        var heard = new SensorHoles(Sensor(kind));
        return Format(Link.OnlySensorHeard, heard);
    }

    /// <summary>The first loss whose end went unsaid gives the start of the time the chat may have missed.</summary>
    private string Heard(News news, bool eyeHeard, DateTimeOffset now)
    {
        string sensor = Sensor(news.Kind);
        if (!eyeHeard)
        {
            var heard = new SensorHoles(sensor);
            return Format(Link.HeardSensor, heard);
        }

        if (news.LostSince is { } since)
        {
            var back = new SensorHeardHoles(Time(now, now), sensor, Time(since, now));
            return Format(Link.SensorHeard, back);
        }

        var withoutLoss = new SensorAtHoles(Time(now, now), sensor);
        return Format(Link.SensorHeardWithoutTimeOfLoss, withoutLoss);
    }

    /// <summary>Every photo names the movement. The one that opened also says when it opened.</summary>
    private static string Photo(EyeNews kind, string began, string ended)
    {
        if (kind == PhotoOpened)
        {
            var opened = new PhotoOpenedHoles(ended, began);
            return Format(Movement.PhotoOpened, opened);
        }

        var at = new AtHoles(began);
        var reason = kind switch
        {
            CutOffTwice => Movement.CutOffTwice,
            PhotoMissing => Movement.PhotoMissing,
            OpenFailed => Movement.OpenFailed,
            PhotoRefused => Movement.PhotoRefused,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        return Format(reason, at);
    }
}
