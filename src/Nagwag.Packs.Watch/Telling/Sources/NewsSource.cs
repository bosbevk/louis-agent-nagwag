using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Packs.Watch.Noticing.NoticingSensors;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;

namespace Nagwag.Packs.Watch.Telling.Sources;

/// <summary>Turns a notice or a photo into news, keeping the same walk for one movement.</summary>
internal sealed class NewsSource(NoticingSensors listened, TimeProvider clock)
{
    private const int MostWalks = 200;
    private const NoticingSensors Both = MotionSensor | Radar;

    private readonly Lock _gate = new();
    private readonly List<News.Walk> _walks = new(MostWalks);
    private readonly NoticingSensors _listened = (listened & ~Both) == None
        ? listened
        : throw new ArgumentOutOfRangeException(nameof(listened));

    private bool _away;
    private NoticingSensors _lost;

    /// <summary>What has changed since the last notice, often nothing.</summary>
    public IReadOnlyList<News> Hear(Notice notice)
    {
        lock (_gate)
        {
            if (notice.By == None || (notice.By & ~_listened) != None)
                throw new ArgumentOutOfRangeException(nameof(notice));

            switch (notice)
            {
                case Notice.Movement movement:
                    var walk = new News.Walk(movement.At);
                    if (_walks.Count == MostWalks) _walks.RemoveAt(0);
                    _walks.Add(walk);
                    return
                    [
                        new News(Noticed(movement.By), movement.At, walk) { IsFromTheStart = movement.IsFromTheStart }
                    ];
                case Notice.Joined joined when joined.By is MotionSensor or Radar:
                    return
                    [
                        new News(Noticed(joined.By), joined.MovementAt, WalkAt(joined.MovementAt))
                        {
                            IsFromTheStart = joined.IsFromTheStart
                        }
                    ];
                case Notice.CantHear { EyeSilentSince: { } since }:
                    if (_away) return [];
                    _away = true;
                    return [new News(EyeLost, since)];
                case Notice.AnswersAgain answer:
                    if (!_away) return [];
                    _away = false;
                    return [new News(EyeHeard, answer.At)];
                case Notice.CantHear silence:
                    return Change(silence.By, silence.Since, lost: true);
                case Notice.HeardAgain reading:
                    return Change(reading.By, reading.At, lost: false);
                case Notice.Gap:
                    return [];
                default:
                    throw new ArgumentOutOfRangeException(nameof(notice));
            }
        }
    }

    /// <summary>How the photo ended, with the walk that led to it.</summary>
    public News Hear(PhotoUse use)
    {
        lock (_gate)
        {
            var kind = use.End switch
            {
                PhotoEnd.Opened => PhotoOpened,
                PhotoEnd.DidntArrive => PhotoMissing,
                PhotoEnd.Refused => PhotoRefused,
                PhotoEnd.CouldntOpen => OpenFailed,
                PhotoEnd.CutOff when use.Tries >= 2 => CutOffTwice,
                PhotoEnd.CutOff when use.Tries == 1 => PhotoMissing,
                _ => throw new ArgumentOutOfRangeException(nameof(use))
            };
            return new News(kind, use.EndedAt, WalkAt(use.MovementAt));
        }
    }

    /// <summary>When the listening ended by a fault of its own.</summary>
    public News HearTheEnd()
    {
        lock (_gate) return new News(ListeningEnded, clock.GetUtcNow());
    }

    /// <summary>When another Eye answered in the place of this chat's.</summary>
    public News HearAnotherEye()
    {
        lock (_gate) return new News(AnotherEye, clock.GetUtcNow());
    }

    /// <summary>Only sensors whose hearing changed have news. A missing Eye leaves their losses alone.</summary>
    private IReadOnlyList<News> Change(NoticingSensors by, DateTimeOffset when, bool lost)
    {
        var changed = lost ? by & ~_lost : by & _lost;
        if (changed == None) return [];
        _lost ^= changed;
        var kind = changed switch
        {
            Both => lost ? BothLost : BothHeard,
            MotionSensor when _listened == Both => lost ? MotionLost : MotionHeard,
            Radar when _listened == Both => lost ? RadarLost : RadarHeard,
            MotionSensor => lost ? OnlyMotionLost : OnlyMotionHeard,
            Radar => lost ? OnlyRadarLost : OnlyRadarHeard,
            _ => throw new ArgumentOutOfRangeException(nameof(by))
        };
        return [new News(kind, when)];
    }

    /// <summary>The sensor or sensors that noticed the movement.</summary>
    private static EyeNews Noticed(NoticingSensors by) => by switch
    {
        MotionSensor => MotionNoticed,
        Radar => RadarNoticed,
        Both => BothNoticed,
        _ => throw new ArgumentOutOfRangeException(nameof(by))
    };

    /// <summary>Take the newest walk with this time. A late photo cannot push a newer walk out.</summary>
    private News.Walk WalkAt(DateTimeOffset began)
    {
        for (int i = _walks.Count - 1; i >= 0; i--)
            if (_walks[i].Began == began) return _walks[i];
        return new News.Walk(began);
    }
}
