using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using static Nagwag.Packs.Watch.Telling.Kinds.NewsRule;

namespace Nagwag.Packs.Watch.Tests.Telling;

/// <summary>What the door remembers while quiet and what it tells when asked to listen again.</summary>
public sealed class QuietTests
{
    private const int Minute = 60;

    /// <summary>The radar is back as last told. Its waiting count has gone.</summary>
    [Test]
    public void Quiet_DropsAnUnsaidLoss()
    {
        var run = RadarLostAgain();

        run.ExpectLines((0, RadarLost), (30, RadarHeard), (7200, RadarLost), (7230, RadarHeard));
        run.ExpectMessages();
    }

    /// <summary>A loss still standing at listen gets its first line with the time it began.</summary>
    [Test]
    public void Listen_TellsHowLongTheRadarHasBeenLost()
    {
        var run = new DoorRun();
        run.Quiet(0);
        run.Give(60, RadarLost);
        run.Give(120, MotionNoticed);
        run.Listen(30 * Minute);
        run.Give(40 * Minute, RadarHeard);
        run.Give(45 * Minute, RadarLost);
        run.Give(46 * Minute, RadarHeard);
        run.Through(56 * Minute);

        run.ExpectLines((1800, RadarLost), (2400, RadarHeard));
        Assert.That(run.Lines.First().Line.When, Is.EqualTo(DateTimeOffset.UnixEpoch.AddMinutes(1)));
        run.ExpectMessages((55 * Minute, Subject.RadarLost, 1, RadarHeard));
    }

    /// <summary>Listen ends the loss the person heard about and the next loss is new.</summary>
    [Test]
    public void Listen_TellsOfARecoveryDuringQuiet()
    {
        var run = new DoorRun();
        run.Give(0, RadarLost);
        run.Quiet(60);
        run.Give(28 * Minute, RadarHeard);
        run.Listen(30 * Minute);
        run.Give(35 * Minute, RadarLost);
        run.Give(36 * Minute, RadarHeard);
        run.Through(46 * Minute);

        run.ExpectLines((0, RadarLost), (1800, RadarHeard), (2100, RadarLost), (2160, RadarHeard));
        run.ExpectMessages();
    }

    /// <summary>Quiet spends no lines and the new count starts after listen.</summary>
    [Test]
    public void Quiet_LeavesTheSensorsTheirLines()
    {
        var run = new DoorRun();
        run.Give(0, RadarNoticed);
        run.Give(3, RadarNoticed);
        run.Quiet(60);
        run.Give(5 * Minute, RadarNoticed);
        run.Give(6 * Minute, MotionNoticed);
        run.Listen(8 * Minute);
        run.Give(9 * Minute, RadarNoticed);
        run.Give(9 * Minute + 5, RadarNoticed);

        Assert.That(run.Door.RadarInHand, Is.EqualTo(10));
        Assert.That(run.Door.MotionInHand, Is.EqualTo(12));
        run.Through(19 * Minute + 5);
        run.ExpectLines((0, RadarNoticed), (540, RadarNoticed));
        run.ExpectMessages((1145, Subject.Radar, 1, RadarNoticed));
    }

    /// <summary>The Eye's message during quiet says nothing about the missing radar.</summary>
    [Test]
    public void Quiet_LetsTheEyeSpeakForItself()
    {
        var run = new DoorRun();
        run.Quiet(0);
        run.Give(60, RadarLost);
        run.Give(120, EyeLost);
        run.Give(150, EyeHeard);
        run.Give(180, EyeLost);
        run.Give(210, EyeHeard);
        run.Listen(20 * Minute);

        run.ExpectLines((120, EyeLost), (150, EyeHeard), (1200, RadarLost));
        Assert.That(run.Lines.Last().Line.When, Is.EqualTo(DateTimeOffset.UnixEpoch.AddMinutes(1)));
        run.ExpectMessages((780, Subject.Eye, 1, EyeHeard));
    }

    /// <summary>The line about both sensors speaks for each, and hearing both ends each loss.</summary>
    [Test]
    public void BothSensorsLost_LeavesNothingToRepeatAtListen()
    {
        var run = new DoorRun();
        run.Quiet(0);
        run.Give(60, RadarLost);
        run.Give(70, MotionLost);
        run.Listen(5 * Minute);
        run.Give(6 * Minute, BothHeard);
        run.Give(20 * Minute, RadarLost);
        run.Through(31 * Minute);

        run.ExpectLines((70, BothLost), (360, BothHeard), (1200, RadarLost));
        run.ExpectMessages();
    }

    /// <summary>When the radar has come back, listen still tells how long the motion sensor has been lost.</summary>
    [Test]
    public void Listen_NamesTheSensorStillLost()
    {
        var run = new DoorRun();
        run.Quiet(0);
        run.Give(60, RadarLost);
        run.Give(70, MotionLost);
        run.Give(120, RadarHeard);
        run.Listen(300);
        run.Give(360, MotionHeard);
        run.Give(1200, RadarLost);
        run.Through(31 * Minute);

        run.ExpectLines((70, BothLost), (120, RadarHeardFirst), (300, MotionLost), (360, BothHeard), (1200, RadarLost));
        Assert.That(run.Lines[2].Line.When, Is.EqualTo(DateTimeOffset.UnixEpoch.AddSeconds(70)));
        run.ExpectMessages();
    }

    /// <summary>Listen gives the pair its closing line even when its second loss was only counted.</summary>
    [Test]
    public void Listen_RenewsThePairsClosingLine()
    {
        var run = new DoorRun();
        run.Quiet(0);
        run.Give(60, RadarLost);
        run.Give(70, MotionLost);
        run.Give(120, BothHeard);
        run.Give(180, BothLost);
        run.Give(240, RadarHeard);
        run.Listen(300);
        run.Give(360, MotionHeard);
        run.Through(24 * Minute);

        run.ExpectLines((70, BothLost), (120, BothHeard), (300, MotionLost), (360, BothHeard));
        Assert.That(run.Lines[2].Line.When, Is.EqualTo(DateTimeOffset.UnixEpoch.AddMinutes(3)));
        run.ExpectMessages((780, Subject.BothLost, 1, BothHeard));
    }

    /// <summary>The last recovery reaches back to the first loss whose end went unsaid.</summary>
    [Test]
    public void HeardAgain_SaysSinceTheFirstLossNobodyWasToldIsOver()
    {
        var run = RadarLostAgain();
        Assert.That(run.Lines.Last().Line.LostSince, Is.EqualTo(DateTimeOffset.UnixEpoch.AddMinutes(1)));
    }

    /// <summary>The radar comes back during quiet and is lost once more after listening resumes.</summary>
    private static DoorRun RadarLostAgain()
    {
        var run = new DoorRun();
        run.Give(0, RadarLost);
        run.Give(30, RadarHeard);
        run.Give(60, RadarLost);
        run.Quiet(120);
        run.Give(180, RadarHeard);
        run.Listen(60 * Minute);
        run.Give(120 * Minute, RadarLost);
        run.Give(120 * Minute + 30, RadarHeard);
        run.Through(131 * Minute);
        return run;
    }

    /// <summary>Quiet lets the end of the only sensor's loss through even after another sensor has answered.</summary>
    [Test]
    public void ASecondSensorReadLater_LeavesTheEndAudible()
    {
        var run = new DoorRun();
        run.Give(0, OnlyMotionLost);
        run.Quiet(60);
        run.Give(120, MotionHeard);

        run.ExpectLines((0, OnlyMotionLost), (120, OnlyMotionHeard));
        run.ExpectMessages();
    }

    /// <summary>The loss of the radar leaves the motion sensor's earlier time intact.</summary>
    [Test]
    public void ThenBothLost_KeepsTheFirstTime()
    {
        var run = new DoorRun();
        run.Give(0, OnlyMotionLost);
        run.Quiet(60);
        run.Give(120, BothLost);
        run.Give(180, RadarHeard);
        run.Listen(240);

        run.ExpectLines((0, OnlyMotionLost), (120, BothLost), (180, RadarHeardFirst), (240, MotionLost));
        Assert.That(run.Lines.Last().Line.When, Is.EqualTo(DateTimeOffset.UnixEpoch));
    }
}
