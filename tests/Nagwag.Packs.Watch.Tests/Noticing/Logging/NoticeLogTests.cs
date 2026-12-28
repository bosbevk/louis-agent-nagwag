using Microsoft.Extensions.Logging;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.Logging;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;

namespace Nagwag.Packs.Watch.Tests.Noticing.Logging;

/// <summary>
/// The line each notice is in the log. None is a warning, which would land on the person's terminal, and none says
/// that somebody was there.
/// </summary>
[TestFixture]
public sealed class NoticeLogTests
{
    private const NoticingSensors MotionSensor = NoticingSensors.MotionSensor;
    private const NoticingSensors Radar = NoticingSensors.Radar;

    private static readonly DateTimeOffset At = new(2026, 12, 28, 21, 4, 5, 678, TimeSpan.Zero);

    /// <summary>One notice of each kind, and the words of its line, written out.</summary>
    private static readonly TestCaseData[] Lines =
    [
        new TestCaseData(new Notice.Movement(At, MotionSensor),
            "The Eye noticed something at 2026-12-28T21:04:05.678Z, by the motion sensor."),
        new TestCaseData(new Notice.Movement(At, Radar),
            "The Eye noticed something at 2026-12-28T21:04:05.678Z, by the radar."),
        new TestCaseData(new Notice.Movement(At, MotionSensor | Radar),
            "The Eye noticed something at 2026-12-28T21:04:05.678Z, by the motion sensor and the radar."),
        new TestCaseData(new Notice.Joined(At, Radar),
            "The Eye noticed the movement of 2026-12-28T21:04:05.678Z by the radar too."),
        new TestCaseData(new Notice.CantHear(At, MotionSensor | Radar),
            "No reading of the motion sensor and the radar since 2026-12-28T21:04:05.678Z, " +
            "so something may be missed."),
        new TestCaseData(new Notice.CantHear(At, MotionSensor | Radar) { EyeSilentSince = At.AddSeconds(1) },
            "No reading of the motion sensor and the radar since 2026-12-28T21:04:05.678Z, " +
            "so something may be missed."),
        new TestCaseData(new Notice.AnswersAgain(At, MotionSensor | Radar),
            "The Eye answers again, since 2026-12-28T21:04:05.678Z."),
        new TestCaseData(new Notice.HeardAgain(At, Radar),
            "There are readings of the radar again, since 2026-12-28T21:04:05.678Z."),
        new TestCaseData(new Notice.Gap(At, At.AddSeconds(3), MotionSensor),
            "No reading of the motion sensor from 2026-12-28T21:04:05.678Z to 2026-12-28T21:04:08.678Z, " +
            "so something may have been missed.")
    ];

    /// <summary>Each kind of notice is exactly one line, below a warning.</summary>
    [TestCaseSource(nameof(Lines))]
    public void EachNotice_IsOneLine_BelowAWarning(object notice, string line)
    {
        var log = new KeptLog<LoggedListening>();

        new NoticeLog(log).Write((Notice)notice);

        Assert.That(log.Lines, Is.EqualTo(new[] { (LogLevel.Information, line) }));
    }

    /// <summary>The cases above hold every kind of notice there is, so a new one has to get its words.</summary>
    [Test]
    public void EveryKindOfNotice_HasItsCase() =>
        Assert.That(Lines.Select(line => line.Arguments[0]!.GetType()).Distinct(),
            Is.EquivalentTo(typeof(Notice).GetNestedTypes(System.Reflection.BindingFlags.NonPublic)));

    /// <summary>
    /// Of one movement of ten asks, noticed by both sensors a moment apart, the log gets two lines, never one for each
    /// yes.
    /// </summary>
    [Test]
    public async Task AMovementOfManyAsks_IsNotALineForEachYes()
    {
        var log = new KeptLog<LoggedListening>();
        var notices = new NoticeLog(log);
        await using var rig = new ListeningRig(now => now switch
        {
            0 => Reply.No,
            1 => Reply.Yes,
            <= 10 => Reply.BothYes,
            _ => Reply.No
        });
        rig.OnTold = notices.Write;

        rig.Pass(15);

        Assert.That(log.Lines.Select(line => line.Text), Is.EqualTo(new[]
        {
            "The Eye noticed something at 2026-12-24T11:49:11.000Z, by the motion sensor.",
            "The Eye noticed the movement of 2026-12-24T11:49:11.000Z by the radar too."
        }));
    }

    /// <summary>
    /// That the listening ended by a fault is a line too, with the fault, and no warning either.
    /// </summary>
    [Test]
    public void TheEndByAFault_IsALine_WithTheFault()
    {
        var log = new KeptLog<LoggedListening>();

        new NoticeLog(log).WriteEnd(new InvalidOperationException("The clock broke."));

        var (level, text) = log.Lines.Single();
        Assert.Multiple(() =>
        {
            Assert.That(level, Is.EqualTo(LogLevel.Information));
            Assert.That(text, Does.StartWith("The listening to the Eye ended by a fault. " +
                "This chat notices nothing more, so open it again."));
            Assert.That(text, Does.Contain("The clock broke."));
        });
    }
}
