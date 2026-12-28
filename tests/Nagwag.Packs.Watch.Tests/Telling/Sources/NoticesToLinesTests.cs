using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;
using Nagwag.Packs.Watch.Telling.Sources;
using Nagwag.Packs.Watch.Tests.Noticing;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using static Nagwag.Packs.Watch.Tests.Noticing.ListeningRig;

namespace Nagwag.Packs.Watch.Tests.Telling.Sources;

/// <summary>The notices, their news and the lines the door gives during a minute of listening.</summary>
public sealed class NoticesToLinesTests
{
    private static readonly LineLimits Limits = new(12, TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(10),
        TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(10), TimeSpan.FromHours(1));

    private static readonly Reply MotionAlone = Reply.Read(motionSensor: false, radar: null);

    /// <summary>After the Eye answers, the radar has five seconds to come back too.</summary>
    [Test]
    public Task AnEyeBackWithOneSensor_ThenNamesTheOther() =>
        ExpectAsync(now => now switch
        {
            0 => Reply.No,
            < 10 => Reply.Nothing,
            _ => MotionAlone
        }, [EyeLost, EyeHeard, RadarLost],
            (5, new News(EyeLost, At(0))),
            (10, new News(EyeHeard, At(10))),
            (15, new News(RadarLost, At(0))));

    /// <summary>The Eye returning accounts for both sensors when neither was lost before it went away.</summary>
    [Test]
    public Task AnEyeBackWithBoth_IsOneLine() =>
        ExpectAsync(now => now is > 0 and < 10 ? Reply.Nothing : Reply.No,
            [EyeLost, EyeHeard],
            (5, new News(EyeLost, At(0))),
            (10, new News(EyeHeard, At(10))));

    /// <summary>The radar's earlier loss ends after the Eye's own line in the same answer.</summary>
    [Test]
    public Task ASensorLostBeforeTheEye_HasItsOwnEnd() =>
        ExpectAsync(now => now switch
        {
            0 => Reply.No,
            <= 6 => MotionAlone,
            < 20 => Reply.Nothing,
            _ => Reply.No
        }, [RadarLost, EyeLost, EyeHeard, RadarHeard],
            (5, new News(RadarLost, At(0))),
            (11, new News(EyeLost, At(6))),
            (20, new News(EyeHeard, At(20))),
            (20, new News(RadarHeard, At(20)) { LostSince = At(0) }));

    /// <summary>The source names each change. The door joins the losses and tells both recoveries in order.</summary>
    [Test]
    public Task TwoLossesApart_AreJoinedByTheDoor() =>
        ExpectAsync(now => now switch
        {
            0 => Reply.No,
            <= 3 => MotionAlone,
            < 20 => Reply.Unread,
            < 25 => MotionAlone,
            _ => Reply.No
        }, [RadarLost, MotionLost, MotionHeard, RadarHeard],
            (5, new News(RadarLost, At(0))),
            (8, new News(BothLost, At(3))),
            (20, new News(MotionHeardFirst, At(20))),
            (25, new News(BothHeard, At(25))));

    /// <summary>Keep the news before the door can join or drop it, and the lines as the person gets them.</summary>
    private static async Task ExpectAsync(Func<double, Reply> script, EyeNews[] incoming,
        params (int Second, News Line)[] expected)
    {
        await using var rig = new ListeningRig(script);
        var source = new NewsSource(Both, rig.Clock);
        var door = new LineDoor(Limits, rig.Clock);
        var kinds = new List<EyeNews>();
        var lines = new List<(DateTimeOffset, News)>();
        var messages = new List<GatheredNews>();
        int handled = 0;
        rig.OnTold = notice =>
        {
            foreach (var news in source.Hear(notice))
            {
                kinds.Add(news.Kind);
                var (line, message) = door.Take(news);
                if (line is not null) lines.Add((rig.Clock.GetUtcNow(), line));
                if (message is not null) messages.Add(message);
            }
            handled++;
        };
        for (int second = 1; second <= 60; second++)
        {
            rig.Pass(1);
            if (door.Take().Message is { } message) messages.Add(message);
        }

        Assert.That(rig.Ended, Is.Empty);
        Assert.That(handled, Is.EqualTo(rig.Told.Count));
        Assert.That(kinds, Is.EqualTo(incoming));
        Assert.That(lines, Is.EqualTo(expected.Select(row => (At(row.Second), row.Line))));
        Assert.That(messages, Is.Empty);
    }
}
