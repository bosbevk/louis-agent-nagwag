using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Timing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;
using Nagwag.Testing.Clocks;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Timing;

/// <summary>The log keeps how long after the sensor each step before a visit's first line was done.</summary>
public sealed class FirstLineLogTests
{
    private static readonly DateTimeOffset Sensor = new(2027, 1, 10, 18, 0, 0, TimeSpan.Zero);

    private DeadlineClock _clock = null!;
    private KeptLog<AwakeWatch> _kept = null!;

    /// <summary>Each test has a clock and a log of its own.</summary>
    [SetUp]
    public void Begin() => (_clock, _kept) = (new DeadlineClock(Sensor), new KeptLog<AwakeWatch>());

    /// <summary>Each step has its own time, and a photo asked for before the sensor has one below zero.</summary>
    [Test]
    public void EachStep_HasItsTime()
    {
        var log = new FirstLineLog(_kept);
        var photo = Take(asked: 0, came: 300);
        log.BeginVisit(Sensor + TimeSpan.FromMilliseconds(100));
        Pass(200);
        log.Note(photo, LookStep.Finder, _clock);
        Pass(1000);
        log.Note(photo, LookStep.Count, _clock);
        Pass(2000);
        log.Note(photo, LookStep.Story, _clock);

        log.NoteLine(photo.TakenAt!.Value, _clock.GetUtcNow());

        Assert.That(FirstLines(_kept), Is.EqualTo((string[])
        [
            "The first line of the visit of 2027-01-10T18:00:00.100Z came 3400 ms after the sensor. Of its photo, in " +
            "ms after the sensor: asked for -100, here 200, person finder 400, count 1400, story 3400, hands not done."
        ]));
    }

    /// <summary>The line is about one photo, so the steps of another aren't its.</summary>
    [Test]
    public void AnotherPhotosSteps_AreNotTold()
    {
        var log = new FirstLineLog(_kept);
        log.BeginVisit(Sensor);
        log.Note(Take(asked: 0, came: 100), LookStep.Story, _clock);

        log.NoteLine(Sensor + TimeSpan.FromHours(1), _clock.GetUtcNow());

        Assert.That(FirstLines(_kept).Single(), Does.EndWith(
            "came 100 ms after the sensor. Of its photo, in ms after the sensor: asked for not done, here not done, " +
            "person finder not done, count not done, story not done, hands not done."));
    }

    /// <summary>The line doesn't wait for the question about the hands, so its times do.</summary>
    [Test]
    public void HandsThatAreStillAsked_AreWaitedFor()
    {
        var log = new FirstLineLog(_kept);
        var photo = Take(asked: 0, came: 100);
        log.BeginVisit(Sensor);
        log.Note(photo, LookStep.HandsPutOff, _clock);
        log.NoteLine(Sensor, _clock.GetUtcNow());
        var beforeTheHands = FirstLines(_kept);
        Pass(700);
        log.Note(photo, LookStep.Hands, _clock);

        Assert.That(beforeTheHands, Is.Empty);
        Assert.That(FirstLines(_kept).Single(), Does.Contain("came 100 ms").And.EndWith("hands 800."));
    }

    /// <summary>That the watch can't look has no photo, so the line that is waited for still comes after it.</summary>
    [Test]
    public void ALineAboutNoPhoto_IsNotIt()
    {
        var log = new FirstLineLog(_kept);
        log.BeginVisit(Sensor);
        log.NoteLine(photoAt: null, Sensor);
        var afterTheFirst = FirstLines(_kept);
        log.NoteLine(Sensor, Sensor);

        Assert.That(afterTheFirst, Is.Empty);
        Assert.That(FirstLines(_kept), Has.Count.EqualTo(1));
    }

    /// <summary>Only a visit's first line is written down, and each visit has one.</summary>
    [Test]
    public void EachVisit_HasOne()
    {
        var log = new FirstLineLog(_kept);
        log.NoteLine(Sensor, Sensor);
        for (var visit = 0; visit < 2; visit++)
        {
            log.BeginVisit(Sensor);
            log.NoteLine(Sensor, Sensor);
            log.NoteLine(Sensor, Sensor);
        }

        Assert.That(FirstLines(_kept), Has.Count.EqualTo(2));
    }

    /// <summary>A watch writes it with every step it did, and with no word of what was seen.</summary>
    [Test]
    public async Task AWatch_WritesItWithEveryStep()
    {
        await using var rig = new JudgeRig(WakeLimits.Default, JudgeRig.Person);
        rig.Follow.ShowCount(1);
        var answers = new Queue<string>([FollowRig.AMan(), """{"hands":"empty","thing":"","bag":"not seen"}"""]);
        rig.Follow.ShowInTurn(() => Task.FromResult(answers.Dequeue()), () => Task.FromResult(answers.Dequeue()));

        rig.Follow.Rig.Move();
        await rig.Follow.Rig.UntilAsync(() => FirstLines(rig.Follow.Rig.Log).Count > 0, "The first line's times");

        var line = FirstLines(rig.Follow.Rig.Log).Single();
        Assert.That(line, Does.Not.Contain("not done"));
        Assert.That(line, Does.Not.Contain("hoodie"));
    }

    private static IReadOnlyList<string> FirstLines(KeptLog<AwakeWatch> log) =>
    [
        .. log.Lines.Select(line => line.Text)
            .Where(text => text.StartsWith("The first line of the visit", StringComparison.Ordinal))
    ];

    private void Pass(int milliseconds) => _clock.Advance(TimeSpan.FromMilliseconds(milliseconds));

    /// <summary>A photo asked for and here after so many milliseconds each, which pass now.</summary>
    private EyePhoto Take(int asked, int came)
    {
        Pass(asked);
        var askedAt = _clock.GetTimestamp();
        Pass(came - asked);
        return new EyePhoto(new byte[] { 1 }, "")
        {
            TakenAt = Sensor,
            AskedAt = askedAt,
            CameAt = _clock.GetTimestamp()
        };
    }
}
