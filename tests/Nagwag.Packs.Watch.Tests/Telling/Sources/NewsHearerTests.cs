using System.Collections.Concurrent;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Hearing;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.Asking;
using Nagwag.Packs.Watch.Noticing.Logging;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Sources;
using Nagwag.Packs.Watch.Tests.Movements;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;
using static Nagwag.Packs.Watch.Noticing.NoticingSensors;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;

namespace Nagwag.Packs.Watch.Tests.Telling.Sources;

/// <summary>
/// The way from what happens beside a chat to the program's news: all of it, in its order, and a fault in the news
/// costs that one thing and never the listening or the photos.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class NewsHearerTests
{
    private const NoticingSensors Both = MotionSensor | Radar;

    private const string FaultLine = "Something the Eye noticed was lost to the chat's lines by a fault of ours " +
                                     "(ArgumentOutOfRangeException).";

    /// <summary>The program's limits, made short enough for a test.</summary>
    private static readonly ListeningLimits Short = new(
        Every: TimeSpan.FromMilliseconds(20),
        Patience: TimeSpan.FromMilliseconds(50),
        Silence: TimeSpan.FromSeconds(30),
        Gap: TimeSpan.FromSeconds(30),
        RadarQuiet: TimeSpan.FromSeconds(10),
        Together: TimeSpan.FromSeconds(30));

    private static readonly DateTimeOffset Began = EventPhotosRig.Began;

    private readonly ConcurrentQueue<News> _told = new();
    private readonly KeptLog<HeardEvents> _faults = new();

    /// <summary>A movement, its photo, the listening's own end and another Eye come once each, in turn.</summary>
    [Test]
    public void EachThing_IsTold_InItsOrder()
    {
        var heard = Hearing(Both);

        heard.Hear(new Notice.Movement(Began, Both));
        heard.Hear(new Notice.Gap(Began, Began, Radar));
        heard.Hear(new PhotoUse(Began, PhotoEnd.Opened, 1, Began));
        heard.HearTheEnd();
        heard.HearAnotherEye();

        Assert.That(_told.Select(news => (news.Kind, news.When)), Is.EqualTo(new[]
        {
            (BothNoticed, Began), (PhotoOpened, Began), (ListeningEnded, Began), (AnotherEye, Began)
        }));
        Assert.That(_faults.Lines, Is.Empty);
    }

    /// <summary>
    /// A notice of a sensor the news knows nothing of is a fault there. The log has it, the asking goes on, and what
    /// the other sensor notices next is news.
    /// </summary>
    [Test]
    public async Task AFaultAtANotice_CostsThatNoticeAlone()
    {
        var heard = Hearing(MotionSensor);
        var log = new KeptLog<LoggedListening>();
        await using var listening = LoggedListening.Start(
            _ => Task.FromResult(new PresenceAnswer(MotionSensor: _faults.Lines.Count > 0, Radar: true)),
            () => ValueTask.CompletedTask, log, Short, heard.Hear, Both, heard.HearTheEnd);

        await using var rig = new EventPhotosRig();
        await rig.UntilAsync(() => log.Lines.Count >= 2, "The notice after the fault");

        Assert.Multiple(() =>
        {
            Assert.That(_faults.Lines.Select(line => line.Text), Is.EqualTo(new[] { FaultLine }));
            Assert.That(_told.Select(news => news.Kind), Is.EqualTo(new[] { MotionNoticed }));
        });
    }

    /// <summary>The same at a photo's end: that photo opened all the same, and the next one is news.</summary>
    [Test]
    public async Task AFaultAtAPhoto_CostsThatNewsAlone()
    {
        var heard = Hearing(Both);
        await using var rig = new EventPhotosRig(tell: use =>
            heard.Hear(_faults.Lines.Count > 0 ? use : use with { End = (PhotoEnd)99 }));
        rig.Move();
        await rig.UntilSaidAsync(1);
        rig.Clock.Advance(rig.Limits.Between);
        rig.Move();
        await rig.UntilSaidAsync(2);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Uses.Select(use => use.End), Is.EqualTo(new[] { PhotoEnd.Opened, PhotoEnd.Opened }));
            Assert.That(_faults.Lines.Select(line => line.Text), Is.EqualTo(new[] { FaultLine }));
            Assert.That(_told.Select(news => news.Kind), Is.EqualTo(new[] { PhotoOpened }));
        });
    }

    /// <summary>A fault of its own ends the listening, and that is news before the log has it.</summary>
    [Test]
    public async Task TheListeningsOwnEnd_IsNews_BeforeTheLog()
    {
        var log = new KeptLog<LoggedListening>();
        var linesThen = -1;
        var heard = Hearing(Both, _ => linesThen = log.Lines.Count);
        // A pause longer than a timer can take breaks the listening after its first ask.
        await using var listening = LoggedListening.Start(_ => Task.FromResult(PresenceAnswer.Nothing),
            () => ValueTask.CompletedTask, log, Short with { Every = TimeSpan.MaxValue }, heard.Hear, Both,
            heard.HearTheEnd);

        await using var rig = new EventPhotosRig();
        await rig.UntilAsync(() => log.Lines.Count == 1, "The end's line in the log");

        Assert.That(_told.Select(news => news.Kind), Is.EqualTo(new[] { ListeningEnded }));
        Assert.That(linesThen, Is.Zero);
    }

    /// <summary>What the program makes for an Eye with these sensors, on a clock that stands still.</summary>
    private HeardEvents Hearing(NoticingSensors listened, Action<News>? besides = null) =>
        new([new NewsHearer(new NewsSource(listened, new FakeTimeProvider(Began)), news =>
        {
            besides?.Invoke(news);
            _told.Enqueue(news);
        })], _faults);
}
