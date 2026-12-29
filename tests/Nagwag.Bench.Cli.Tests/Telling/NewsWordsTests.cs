using System.Reflection;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Bench.Cli.Tests.Telling.NewsSentences;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using static Nagwag.Packs.Watch.Telling.Kinds.NewsRule;

namespace Nagwag.Bench.Cli.Tests.Telling;

/// <summary>What the chat says for every answer from the door, at the person's own time of day.</summary>
public sealed class NewsWordsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 8, 32, 10, TimeSpan.Zero);
    private static readonly DateTimeOffset When = Now.AddSeconds(-4);
    private static readonly DateTimeOffset Began = Now.AddSeconds(-10);

    /// <summary>A zone of the test's own, five and a half hours ahead of UTC.</summary>
    private static FakeTimeProvider Clock(DateTimeOffset now)
    {
        var clock = new FakeTimeProvider(now);
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("ahead", TimeSpan.FromMinutes(330), null, null));
        return clock;
    }

    /// <summary>The movement, the event and the screen each have their own time.</summary>
    private static News One(EyeNews kind) => new(kind, When, new News.Walk(Began)) { LostSince = Began };

    /// <summary>Every line, each way a subject can stand, and the whole message in speaking order.</summary>
    [Test]
    public void EveryKind_HasItsSentence_LetterForLetter()
    {
        var words = new NewsWords(Clock(Now));
        Assert.That(Lines.Keys, Is.EquivalentTo(Enum.GetValues<EyeNews>()));
        Assert.That(Lines.Values, Is.Unique);
        foreach (var (kind, text) in Lines) Assert.That(words.Line(One(kind)), Is.EqualTo(text));
        foreach (var (kind, heard, text) in AtListen)
            Assert.That(words.Line(AtListenNews(kind, heard), heard), Is.EqualTo(text));

        CheckEntries(words);
        CheckWholeMessage(words);
        CheckSources();
    }

    /// <summary>Even with a known loss, a recovery while the Eye is away must use the past tense.</summary>
    private static News AtListenNews(EyeNews kind, bool heard) =>
        heard ? One(kind) with { LostSince = null } : One(kind);

    /// <summary>Only the states in one row of the table may share a sentence.</summary>
    private static void CheckEntries(NewsWords words)
    {
        Assert.That(Entries.Select(row => row.About).Distinct(), Is.EquivalentTo(Enum.GetValues<Subject>()));
        var states = Entries.SelectMany(row => row.States.Select(kind => (row.About, kind)));
        var counted = Enum.GetValues<EyeNews>().Where(kind => For(kind).About.HasValue);
        Assert.That(states, Is.EquivalentTo(counted.Select(kind => (For(kind).About!.Value, kind))));
        Assert.That(Entries.SelectMany(row => new[] { row.One, row.Three, row.None }).OfType<string>(), Is.Unique);

        foreach (var (about, kinds, one, three, none) in Entries)
            foreach (var kind in kinds)
            {
                Assert.That(words.Message(Single(about, kind, 1)), Is.EqualTo(At + one));
                Assert.That(words.Message(Single(about, kind, 3)), Is.EqualTo(At + three));
                if (NeverEmpty.Contains(about))
                    Assert.That(() => words.Message(Single(about, kind, 0)), Throws.InvalidOperationException);
                else
                    Assert.That(words.Message(Single(about, kind, 0)), Is.EqualTo(At + none));
            }
    }

    /// <summary>Only a count carries a time for its oldest occurrence.</summary>
    private static GatheredNews Single(Subject about, EyeNews kind, int count) =>
        new([new GatheredNews.Entry(about, count, kind, count == 0 ? null : When)]);

    /// <summary>The time stands once at the front, with one row per subject.</summary>
    private static void CheckWholeMessage(NewsWords words)
    {
        var message = new GatheredNews([
            new(Subject.Eye, 1, EyeHeard, When),
            new(Subject.BothLost, 0, BothHeard, null),
            new(Subject.MotionLost, 0, MotionHeard, null),
            new(Subject.RadarLost, 1, RadarLost, When),
            new(Subject.Photos, 3, PhotoMissing, When),
            new(Subject.Both, 1, BothNoticed, When),
            new(Subject.Motion, 3, MotionNoticed, When),
            new(Subject.Radar, 1, RadarNoticed, When)
        ]);
        Assert.That(words.Message(message), Is.EqualTo(
            "14:02:10 I lost the Eye at 14:02:06. Right now I hear it again, but I may have missed something.\n" +
            "I heard both sensors again.\n" +
            "I heard the motion sensor again.\n" +
            "I lost the radar at 14:02:06, and I can't hear it now.\n" +
            "Photos that didn't open since 14:02:06: 3.\n" +
            "The motion sensor and the radar noticed something at 14:02:06.\n" +
            "The motion sensor noticed something 3 times since 14:02:06.\n" +
            "The radar noticed something at 14:02:06."));
    }

    /// <summary>Each internal notice or photo result has a line or an explicit reason for silence.</summary>
    private static void CheckSources()
    {
        var pack = typeof(News).Assembly;
        var notice = pack.GetType("Nagwag.Packs.Watch.Noticing.Notice", true)!;
        var sensors = pack.GetType("Nagwag.Packs.Watch.Noticing.NoticingSensors", true)!;
        var photos = pack.GetType("Nagwag.Packs.Watch.Movements.PhotoEnd", true)!;
        string[] silentNotices = ["Gap"];
        string[] silentSensors = ["None"];
        var notices = new Dictionary<string, EyeNews[]>
        {
            ["Movement"] = [MotionNoticed, RadarNoticed, BothNoticed],
            ["Joined"] = [MotionNoticed, RadarNoticed],
            ["CantHear"] = [EyeLost, MotionLost, RadarLost, BothLost, OnlyMotionLost, OnlyRadarLost],
            ["AnswersAgain"] = [EyeHeard],
            ["HeardAgain"] = [MotionHeard, RadarHeard, MotionHeardFirst, RadarHeardFirst,
                BothHeard, OnlyMotionHeard, OnlyRadarHeard]
        };
        var ends = new Dictionary<string, EyeNews>
        {
            ["Opened"] = PhotoOpened,
            ["DidntArrive"] = PhotoMissing,
            ["Refused"] = PhotoRefused,
            ["CutOff"] = CutOffTwice,
            ["CouldntOpen"] = OpenFailed
        };
        var variants = notice.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic)
            .Where(notice.IsAssignableFrom);
        Assert.That(variants.Select(type => type.Name), Is.EquivalentTo(notices.Keys.Concat(silentNotices)));
        Assert.That(Enum.GetNames(sensors), Is.EquivalentTo(new[] { "MotionSensor", "Radar" }.Concat(silentSensors)));
        Assert.That(Enum.GetNames(photos), Is.EquivalentTo(ends.Keys));
        Assert.That(notices.Values.SelectMany(values => values).Concat(ends.Values).Distinct(),
            Is.EquivalentTo(Lines.Keys.Except([AnotherEye, ListeningEnded])));
    }

    /// <summary>The chat reports a sighting without guessing who moved or what a picture shows.</summary>
    [Test]
    public void TheLine_NeverSaysSomebodyOrNobody()
    {
        var words = new NewsWords(Clock(Now));
        foreach (var kind in Enum.GetValues<EyeNews>()) CheckWords(kind, words.Line(One(kind)));
        foreach (var (kind, heard, _) in AtListen)
            CheckWords(kind, words.Line(AtListenNews(kind, heard), heard));
        foreach (var row in Entries)
            foreach (var kind in row.States)
                foreach (int count in new[] { 0, 1, 3 })
                {
                    if (count == 0 && NeverEmpty.Contains(row.About)) continue;
                    CheckWords(kind, words.Message(Single(row.About, kind, count)));
                }
    }

    /// <summary>The list of kinds allowed to say somebody stays visible even while empty.</summary>
    private static void CheckWords(EyeNews kind, string text)
    {
        EyeNews[] maySaySomebody = [];
        string[] never = ["nobody", "no one", "anybody", "anyone", "someone", "person", "people", "animal",
            "intruder", "safe", "all clear", "yesterday", "today", "more times"];
        foreach (var word in never) Assert.That(text, Does.Not.Contain(word).IgnoreCase);
        if (!maySaySomebody.Contains(kind)) Assert.That(text, Does.Not.Contain("somebody").IgnoreCase);
        if (kind is MotionNoticed or RadarNoticed or BothNoticed)
            foreach (var word in new[] { "photo", "camera", "movement" })
                Assert.That(text, Does.Not.Contain(word).IgnoreCase);
    }

    /// <summary>The other sensor of a movement already told of is said to notice it too.</summary>
    [TestCase(RadarNoticed, "14:02:06 The radar notices it too.")]
    [TestCase(MotionNoticed, "14:02:06 The motion sensor notices it too.")]
    public void TheOtherSensor_IsSaidToNoticeItToo(EyeNews kind, string line) =>
        Assert.That(new NewsWords(Clock(Now)).Line(new News(kind, When) { IsAlso = true }), Is.EqualTo(line));

    /// <summary>A line that stands for several movements says how many, and since when.</summary>
    [TestCase(RadarNoticed, "14:02:10 The radar noticed something 3 times since 14:02:06.")]
    [TestCase(BothNoticed,
        "14:02:10 The motion sensor and the radar noticed something 3 times since 14:02:06.")]
    public void SeveralMovementsInOneLine_AreCounted(EyeNews kind, string line)
    {
        // Within one second of the clock there is only one time to name.
        var news = new News(kind, When) { Times = 3, LastAt = When.AddMilliseconds(999) };

        Assert.That(new NewsWords(Clock(Now)).Line(news), Is.EqualTo(line));
    }

    /// <summary>Movements at different times are named by the first and the last, in a line and in a message.</summary>
    [TestCase(RadarNoticed, Subject.Radar,
        "14:02:06 to 14:02:09 The radar noticed something, 3 times.",
        "14:02:10 The radar noticed something 3 times from 14:02:06 to 14:02:09.")]
    [TestCase(BothNoticed, Subject.Both,
        "14:02:06 to 14:02:09 The motion sensor and the radar noticed something, 3 times.",
        "14:02:10 The motion sensor and the radar noticed something 3 times from 14:02:06 to 14:02:09.")]
    public void SeveralMovementsApart_NameTheFirstAndTheLast(EyeNews kind, Subject about, string line, string message)
    {
        var words = new NewsWords(Clock(Now));
        var last = When.AddSeconds(3);
        var counted = new GatheredNews.Entry(about, 3, kind, When) { LastAt = last };

        Assert.Multiple(() =>
        {
            Assert.That(words.Line(new News(kind, When) { Times = 3, LastAt = last }), Is.EqualTo(line));
            Assert.That(words.Message(new GatheredNews([counted])), Is.EqualTo(message));
        });
    }

    /// <summary>Each hole gets its own local date, even when the UTC day has stayed the same.</summary>
    [Test]
    [SetCulture("de-DE")]
    public void Midnight_ChangesOnlyTheDatesThatNeedIt()
    {
        var before = new DateTimeOffset(2026, 12, 27, 18, 29, 59, TimeSpan.Zero);
        var clock = Clock(before);
        var words = new NewsWords(clock);
        var sighting = new News(RadarNoticed, before);
        Assert.That(words.Line(sighting), Is.EqualTo("23:59:59 The radar noticed something."));
        clock.Advance(TimeSpan.FromSeconds(2));
        Assert.That(words.Line(sighting), Is.EqualTo("27 December 23:59:59 The radar noticed something."));
        var photo = new News(PhotoOpened, clock.GetUtcNow(), new News.Walk(before));
        Assert.That(words.Line(photo), Is.EqualTo(
            "00:00:01 Used for 27 December 23:59:59: the camera, 1 photo, opened."));
        var recovery = new News(MotionHeard, clock.GetUtcNow()) { LostSince = before };
        Assert.That(words.Line(recovery), Is.EqualTo(
            "00:00:01 I hear the motion sensor again. I may have missed something since 27 December 23:59:59."));
        var count = new GatheredNews([new(Subject.Motion, 3, MotionNoticed, before)]);
        Assert.That(words.Message(count), Is.EqualTo(
            "00:00:01 The motion sensor noticed something 3 times since 27 December 23:59:59."));
    }
}
