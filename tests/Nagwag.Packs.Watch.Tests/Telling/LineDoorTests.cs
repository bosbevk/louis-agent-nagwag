using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using static Nagwag.Packs.Watch.Telling.Kinds.NewsRule;

namespace Nagwag.Packs.Watch.Tests.Telling;

/// <summary>What the chat says first, and what its next message gathers, on a clock the tests move.</summary>
public sealed class LineDoorTests
{
    private const int Minute = 60;

    /// <summary>The oldest waiting movement starts the ten minutes, and the message empties the count.</summary>
    [Test]
    public void TheFirstLineComesAtOnce_ThenOneMessageWithTheRest()
    {
        var run = new DoorRun();
        for (int at = 0; at <= 9; at += 3) run.Give(at, RadarNoticed);
        run.Through(80 * Minute);

        run.ExpectLines((0, RadarNoticed));
        run.ExpectMessages((603, Subject.Radar, 3, RadarNoticed));
    }

    /// <summary>Each sensor spends its own lines. Any sighting starts its ten minutes of quiet over.</summary>
    [Test]
    public void EachSensor_Has12InHand()
    {
        foreach (var extra in new double[][] { [], [780], [779.9], [480, 780] })
        {
            var run = new DoorRun();
            for (int at = 0; at <= 180; at += 15) run.Give(at, RadarNoticed);
            run.Give(185, MotionNoticed);
            foreach (double at in extra) run.Give(at, RadarNoticed);
            run.Through(13 * Minute);

            bool refilled = extra is [780];
            var lines = Enumerable.Range(0, 12).Select(i => (i * 15d, RadarNoticed)).ToList();
            lines.Add((185, MotionNoticed));
            if (refilled) lines.Add((780, RadarNoticed));
            run.ExpectLines([.. lines]);
            run.ExpectMessages((780, Subject.Radar, refilled ? 1 : 1 + extra.Length, RadarNoticed));
        }
    }

    /// <summary>Twelve lines and fifteen messages account for every radar alarm over ten hours.</summary>
    [Test]
    public void ANightOfTheCable_TakesAtMost29Lines()
    {
        var run = new DoorRun();
        run.RadarUntil(600 * Minute);
        run.Through(670 * Minute);

        run.ExpectLines([.. Enumerable.Range(0, 12).Select(i => (i * 21d, RadarNoticed))]);
        int[] times = [852, 1461, 2070, 2679, 3288, 3897, 7497, 11097, 14697, 18297, 21897, 25497, 29097, 32697, 36297];
        int[] counts = [29, 29, 29, 29, 29, 29, 172, 171, 171, 172, 171, 172, 171, 172, 157];
        run.ExpectMessages([.. times.Select((at, i) => ((double)at, Subject.Radar, counts[i], RadarNoticed))]);
        Assert.That(run.Lines.Count + run.Messages.Sum(message => message.News.Entries.Single().Count),
            Is.EqualTo(1715));
    }

    /// <summary>The first loss and return are heard. The later losses say how the Eye stands when told.</summary>
    [Test]
    public void CantHear_IsNeverSwallowed()
    {
        var run = new DoorRun();
        run.Give(0, MotionNoticed);
        run.LoseAndHear(60);
        run.Through(135 * Minute);

        run.ExpectLines((0, MotionNoticed), (1, EyeLost), (31, EyeHeard));
        run.ExpectMessages((661, Subject.Eye, 11, EyeLost), (1321, Subject.Eye, 11, EyeLost),
            (1981, Subject.Eye, 11, EyeLost), (2641, Subject.Eye, 11, EyeLost),
            (3301, Subject.Eye, 11, EyeLost), (3961, Subject.Eye, 4, EyeHeard));
    }

    /// <summary>An Eye that was back for two minutes and goes again has a line at both ends once more.</summary>
    [Test]
    public void TheNextAbsence_HasItsOwnLines()
    {
        var run = new DoorRun();
        run.Give(0, EyeLost);
        run.Give(50, EyeHeard);
        run.Give(170, EyeLost);
        run.Give(220, EyeHeard);
        run.Through(20 * Minute);

        run.ExpectLines((0, EyeLost), (50, EyeHeard), (170, EyeLost), (220, EyeHeard));
        run.ExpectMessages();
    }

    /// <summary>A failure is new again at ten minutes, even with the previous hour's count waiting.</summary>
    [Test]
    public void ATroubleEvery9Minutes_IsNewOnlyOnce()
    {
        foreach (double? extra in new double?[] { null, 7620, 7619.9 })
        {
            var run = new DoorRun();
            for (int at = 0; at <= 117 * Minute; at += 9 * Minute) run.Give(at, OpenFailed);
            if (extra.HasValue) run.Give(extra.Value, OpenFailed);
            run.Through(134 * Minute);

            if (extra == 7620) run.ExpectLines((0, OpenFailed), (7620, OpenFailed));
            else run.ExpectLines((0, OpenFailed));
            run.ExpectMessages((19 * Minute, Subject.Photos, 2, OpenFailed),
                (37 * Minute, Subject.Photos, 2, OpenFailed),
                (55 * Minute, Subject.Photos, 2, OpenFailed), (73 * Minute, Subject.Photos, 2, OpenFailed),
                (133 * Minute, Subject.Photos, extra == 7619.9 ? 6 : 5, OpenFailed));
        }
    }

    /// <summary>A message empties all three counts. Only the radar has more to tell ten minutes later.</summary>
    [Test]
    public void TheSecondMessage_NamesOnlyWhatWentOn()
    {
        var run = new DoorRun();
        run.Give(0, RadarNoticed);
        run.Give(3, RadarNoticed);
        run.Give(20, MotionNoticed);
        run.Give(23, MotionNoticed);
        run.Give(60, EyeLost);
        run.Give(90, EyeHeard);
        run.Give(120, EyeLost);
        run.Give(150, EyeHeard);
        run.Give(620, RadarNoticed);
        run.Give(623, RadarNoticed);
        run.Through(1223);

        run.ExpectLines((0, RadarNoticed), (20, MotionNoticed), (60, EyeLost), (90, EyeHeard), (620, RadarNoticed));
        run.ExpectMessages((603, Subject.Eye, 1, EyeHeard), (603, Subject.Motion, 1, MotionNoticed),
            (603, Subject.Radar, 1, RadarNoticed), (1223, Subject.Radar, 1, RadarNoticed));
    }

    /// <summary>The photos' message gathers the hourly radar count and starts the radar's next hour.</summary>
    [Test]
    public void AnotherSubjectTellsTheHourlyRadar_AndStartsItsHourAgain()
    {
        var run = new DoorRun();
        run.RadarUntil(65 * Minute);
        run.Give(65 * Minute, PhotoMissing);
        run.RadarUntil(66 * Minute);
        run.Give(66 * Minute, PhotoMissing);
        run.RadarUntil(136 * Minute);

        var later = run.Messages.Skip(6).ToList();
        Assert.That(later.Select(message => message.At), Is.EqualTo(new double[] { 76 * Minute, 136 * Minute }));
        Assert.That(later[0].News.Entries.Select(entry => (entry.About, entry.Count)),
            Is.EqualTo(new[] { (Subject.Photos, 1), (Subject.Radar, 32) }));
        Assert.That(later[1].News.Entries.Single().About, Is.EqualTo(Subject.Radar));
        Assert.That(later[1].News.Entries.Single().Count, Is.EqualTo(171));
    }

    /// <summary>The same news waits an hour, unless both noticed it or a change of standing lasts.</summary>
    [Test]
    public void AfterAnHourOfTheSame_ItComesOnceAnHour()
    {
        var alone = new DoorRun();
        alone.RadarUntil(125 * Minute);
        Assert.That(alone.Messages.Skip(5).Select(message => message.At), Is.EqualTo(new double[] { 3897, 7497 }));

        var together = BothDuringTheHour();
        together.RadarUntil(140 * Minute + 5);
        Assert.That(together.Lines.Skip(12).Select(line => (line.At, line.Line.Kind)),
            Is.EqualTo(new[] { (4200d, BothNoticed) }));
        Assert.That(together.Messages.Skip(6).Select(message => message.At), Is.EqualTo(new double[] { 4805, 8405 }));
        Assert.That(together.Messages[6].News.Entries.Select(entry => (entry.About, entry.Count)),
            Is.EqualTo(new[] { (Subject.Both, 1), (Subject.Radar, 43) }));
        Assert.That(together.Messages[7].News.Entries.Select(entry => (entry.About, entry.Count)),
            Is.EqualTo(new[] { (Subject.Radar, 172) }));

        var back = new DoorRun();
        back.LoseAndHear(67);
        back.Through(126 * Minute + 1);
        Assert.That(back.Messages.Skip(5).Select(message => message.At), Is.EqualTo(new double[] { 3961, 4591 }));
        var lost = back.Messages[5].News.Entries.Single();
        Assert.That((lost.About, lost.Count, lost.Now), Is.EqualTo((Subject.Eye, 11, EyeLost)));
        Assert.That(back.Messages[6].News.Entries.Single(),
            Is.EqualTo(new GatheredNews.Entry(Subject.Eye, 0, EyeHeard, null)));

        var stillChanging = new DoorRun();
        stillChanging.LoseAndHear(127);
        Assert.That(stillChanging.Messages.Skip(5).Select(message => message.At),
            Is.EqualTo(new double[] { 3961, 7561 }));
        var last = stillChanging.Messages.Last().News.Entries.Single();
        Assert.That((last.About, last.Count, last.Now), Is.EqualTo((Subject.Eye, 60, EyeLost)));
    }

    /// <summary>Keeping the radar's old hour would bring a message at 124:57, after the one at 80:05.</summary>
    [Test]
    public void TheMessageAtEightyMinutesAndFiveSeconds_CancelsTheOldHour()
    {
        var run = BothDuringTheHour();
        run.RadarUntil(124 * Minute + 57);
        Assert.That(run.Messages.Last().At, Is.EqualTo(80 * Minute + 5));
    }

    /// <summary>Both sensors notice two further movements while the radar continues every 21 seconds.</summary>
    private static DoorRun BothDuringTheHour()
    {
        var run = new DoorRun();
        run.RadarUntil(70 * Minute);
        run.Give(70 * Minute, BothNoticed);
        run.Give(70 * Minute + 5, BothNoticed);
        return run;
    }

    /// <summary>A counted failure leaves both sensors' sighting waiting. An opened photo tells it.</summary>
    [Test]
    public void EachMovement_StandsInOneSentence()
    {
        var run = new DoorRun();
        var first = run.Give(0, BothNoticed);
        run.Give(2, PhotoMissing, first);
        var missing = run.Give(5, BothNoticed);
        var opened = run.Give(7, BothNoticed);
        run.Give(9, BothNoticed);
        run.Give(10, PhotoMissing, missing);
        run.Give(11, PhotoOpened, opened);
        run.Through(80 * Minute);

        run.ExpectLines((0, BothNoticed), (2, PhotoMissing), (11, PhotoOpened));
        Assert.That(run.Lines.Last().Line.Movement?.Began, Is.EqualTo(DateTimeOffset.UnixEpoch.AddSeconds(7)));
        run.ExpectMessages((605, Subject.Photos, 1, PhotoMissing), (605, Subject.Both, 2, BothNoticed));
        Assert.That(run.Messages.Single().News.Entries.Select(entry => entry.Since),
            Is.EqualTo(new[] { DateTimeOffset.UnixEpoch.AddSeconds(10), DateTimeOffset.UnixEpoch.AddSeconds(5) }));
    }

    /// <summary>A movement's own line leaves its photo failure to be told separately.</summary>
    [Test]
    public void APhotoCanFail_AfterBothSensorsHadTheirLine()
    {
        var run = new DoorRun();
        for (int at = 0; at <= 1200; at += 240)
        {
            var walk = run.Give(at, BothNoticed);
            run.Give(at + 2, at == 1200 ? PhotoOpened : PhotoMissing, walk);
        }
        run.Through(30 * Minute);

        run.ExpectLines((0, BothNoticed), (2, PhotoMissing), (240, BothNoticed), (480, BothNoticed),
            (720, BothNoticed), (960, BothNoticed), (1200, BothNoticed), (1202, PhotoOpened));
        Assert.That(run.Lines.Last().Line.Movement?.Began, Is.EqualTo(DateTimeOffset.UnixEpoch.AddMinutes(20)));
        run.ExpectMessages((842, Subject.Photos, 3, PhotoMissing), (1562, Subject.Photos, 1, PhotoMissing));
    }

    /// <summary>The first failure tells the waiting movement in its own line.</summary>
    [Test]
    public void APhotoFailureLine_TakesTheMovementOutOfTheCount()
    {
        var run = new DoorRun();
        run.Give(0, BothNoticed);
        var walk = run.Give(5, BothNoticed);
        run.Give(7, PhotoMissing, walk);
        run.Through(11 * Minute);

        run.ExpectLines((0, BothNoticed), (7, PhotoMissing));
        run.ExpectMessages();
    }

    /// <summary>Both sensors together bring the hourly photo count forward and start its next hour.</summary>
    [Test]
    public void BothSensors_BringThePhotoFailuresWithThem()
    {
        var run = new DoorRun();
        for (int minute = 0; minute <= 81; minute += 9) run.Give(minute * Minute, OpenFailed);
        var lines = new List<(double, EyeNews)> { (0, OpenFailed) };
        for (int at = 87 * Minute; at < 90 * Minute; at += 15)
        {
            run.Give(at, MotionNoticed);
            run.Give(at + 5, RadarNoticed);
            lines.Add((at, MotionNoticed));
            lines.Add((at + 5, RadarNoticed));
        }
        run.Give(90 * Minute, OpenFailed);
        var walk = run.Give(90 * Minute, BothNoticed);
        run.Give(90 * Minute + 2, OpenFailed, walk);
        for (int minute = 99; minute <= 117; minute += 9) run.Give(minute * Minute, OpenFailed);
        run.Through(161 * Minute);

        run.ExpectLines(lines.ToArray());
        run.ExpectMessages((19 * Minute, Subject.Photos, 2, OpenFailed),
            (37 * Minute, Subject.Photos, 2, OpenFailed), (55 * Minute, Subject.Photos, 2, OpenFailed),
            (73 * Minute, Subject.Photos, 2, OpenFailed), (100 * Minute, Subject.Photos, 4, OpenFailed),
            (100 * Minute, Subject.Both, 1, BothNoticed), (160 * Minute, Subject.Photos, 2, OpenFailed));
    }

    /// <summary>Every kind has a rule for speaking first and a choice about keeping quiet.</summary>
    [Test]
    public void EveryKindOfLine_HasItsRule()
    {
        EyeNews[] noticed = [MotionNoticed, RadarNoticed, BothNoticed];
        EyeNews[] ordinary =
        [
            MotionLost, MotionHeard, RadarLost, RadarHeard, CutOffTwice, PhotoMissing, OpenFailed, PhotoRefused,
            PhotoOpened
        ];
        EyeNews[] urgent =
        [
            EyeLost, EyeHeard, BothLost, MotionHeardFirst, RadarHeardFirst, BothHeard, OnlyMotionLost, OnlyMotionHeard,
            OnlyRadarLost, OnlyRadarHeard, AnotherEye, ListeningEnded
        ];

        var expected = noticed.Select(kind => (kind, 1, true))
            .Concat(ordinary.Select(kind => (kind, 2, true)))
            .Concat(urgent.Select(kind => (kind, 5, false)));
        var actual = Enum.GetValues<EyeNews>().Select(kind =>
        {
            var rule = NewsRule.For(kind);
            return (kind, rule.Number, rule.QuietStops);
        });
        Assert.That(actual, Is.EquivalentTo(expected));
    }

    /// <summary>A shared line uses one of the motion sensor's but closes both sensors' ten-second gaps.</summary>
    [Test]
    public void BothInOneAnswer_IsOneLine()
    {
        var run = new DoorRun();
        run.Give(0, BothNoticed);
        Assert.That((run.Door.MotionInHand, run.Door.RadarInHand), Is.EqualTo((11, 12)));
        run.Give(6, RadarNoticed);
        run.Through(606);

        run.ExpectLines((0, BothNoticed));
        run.ExpectMessages((606, Subject.Radar, 1, RadarNoticed));
    }

    /// <summary>Either sensor can pay for a shared line. If neither can, both are named within ten minutes.</summary>
    [Test]
    public void BothInOneAnswer_ComesWhenEitherCould()
    {
        foreach (var empty in new[] { RadarNoticed, MotionNoticed })
        {
            var run = new DoorRun();
            for (int i = 0; i < 12; i++) run.Give(i * 15, empty);
            run.Give(180, BothNoticed);
            Assert.That(run.Lines.Last().Line.Kind, Is.EqualTo(BothNoticed));
            Assert.That((run.Door.MotionInHand, run.Door.RadarInHand),
                Is.EqualTo(empty == RadarNoticed ? (11, 0) : (0, 11)));
        }

        var recent = new DoorRun();
        recent.Give(0, RadarNoticed);
        recent.Give(3, BothNoticed);
        recent.ExpectLines((0, RadarNoticed), (3, BothNoticed));
        Assert.That((recent.Door.MotionInHand, recent.Door.RadarInHand), Is.EqualTo((11, 11)));

        var neither = new DoorRun();
        neither.Give(0, BothNoticed);
        neither.Give(5, BothNoticed);
        neither.Through(605);
        neither.ExpectLines((0, BothNoticed));
        neither.ExpectMessages((605, Subject.Both, 1, BothNoticed));

        var hourly = BothDuringTheHour();
        hourly.Through(4805);
        Assert.That(hourly.Messages.Last().At, Is.EqualTo(4805));
        Assert.That(hourly.Messages.Last().News.Entries.Select(entry => (entry.About, entry.Count)),
            Is.EqualTo(new[] { (Subject.Both, 1), (Subject.Radar, 15) }));
    }

    /// <summary>The other sensor can take a waiting movement or tell it after the count came out.</summary>
    [Test]
    public void TheSecondSensorsLine_TakesItOutOfTheCount()
    {
        foreach (bool another in new[] { true, false })
        {
            var run = new DoorRun();
            run.Give(0, RadarNoticed);
            var waiting = run.Give(5, RadarNoticed);
            run.Give(7, MotionNoticed, waiting);
            if (another) run.Give(9, RadarNoticed);
            run.Through(80 * Minute);

            run.ExpectLines((0, RadarNoticed), (7, MotionNoticed));
            Assert.That(run.Lines.Last().Line.When, Is.EqualTo(DateTimeOffset.UnixEpoch.AddSeconds(5)));
            if (another) run.ExpectMessages((609, Subject.Radar, 1, RadarNoticed));
            else run.ExpectMessages();
        }

        var later = new DoorRun();
        later.Give(0, RadarNoticed);
        later.Give(5, RadarNoticed);
        later.Give(598, RadarNoticed);
        var told = later.Give(604, RadarNoticed);
        later.Give(606, MotionNoticed, told);
        later.Give(607, RadarNoticed);
        later.Through(80 * Minute);

        later.ExpectLines((0, RadarNoticed), (598, RadarNoticed), (606, MotionNoticed));
        Assert.That(later.Lines.Last().Line.When, Is.EqualTo(DateTimeOffset.UnixEpoch.AddSeconds(604)));
        later.ExpectMessages((605, Subject.Radar, 2, RadarNoticed), (1207, Subject.Radar, 1, RadarNoticed));
    }

    /// <summary>The oldest movement keeps its time of day. Only steady time decides when it is told.</summary>
    [Test]
    public void ATimeOfDayThatJumps_MovesNoMessage()
    {
        foreach (int hours in new[] { 1, -1 })
        {
            var run = new DoorRun();
            for (int at = 0; at <= 9; at += 3) run.Give(at, RadarNoticed);
            run.Through(5 * Minute);
            run.Jump(TimeSpan.FromHours(hours));
            run.Through(80 * Minute);

            run.ExpectLines((0, RadarNoticed));
            run.ExpectMessages((603, Subject.Radar, 3, RadarNoticed));
            Assert.That(run.Messages.Single().News.Entries.Single().Since,
                Is.EqualTo(DateTimeOffset.UnixEpoch.AddSeconds(3)));
        }
    }
}
