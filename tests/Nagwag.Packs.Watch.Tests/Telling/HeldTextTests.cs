using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using static Nagwag.Packs.Watch.Telling.Kinds.NewsRule;

namespace Nagwag.Packs.Watch.Tests.Telling;

/// <summary>
/// A text the screen still holds back, as it does while a question is open, counts as waiting: whatever comes meanwhile
/// joins it, so in the end there is one text with everything in it once.
/// </summary>
public sealed class HeldTextTests
{
    /// <summary>The first movement had a line of its own, and is one of the number once others join it.</summary>
    [Test]
    public void FiveMinutesOfMovement_AreOneMessage_WithTheFirstInItsNumber()
    {
        var run = new DoorRun();
        run.Give(0, RadarNoticed);
        for (int at = 21; at <= 300; at += 21) run.GiveHeld(at, RadarNoticed);

        run.ExpectLines((0, RadarNoticed));
        var last = run.Messages[^1].News.Entries.Single();
        Assert.Multiple(() =>
        {
            Assert.That((last.About, last.Count), Is.EqualTo((Subject.Radar, 15)));
            Assert.That(last.Since, Is.EqualTo(DateTimeOffset.UnixEpoch), "Since the first one, which had the line.");
            Assert.That(last.LastAt, Is.EqualTo(DateTimeOffset.UnixEpoch.AddSeconds(294)), "Until the last one.");
            Assert.That(run.Door.RadarInHand, Is.EqualTo(11), "Only the first one was paid for.");
        });
    }

    /// <summary>A line of several movements that has to be counted keeps how many they were and both ends.</summary>
    [Test]
    public void ALineOfSeveralMovements_ThatIsCounted_KeepsItsNumberAndBothEnds()
    {
        var run = new DoorRun();
        var first = DateTimeOffset.UnixEpoch;
        var last = first.AddSeconds(3);
        run.GiveHeld(5, new News(BothNoticed, first, new News.Walk(first)) { Times = 2, LastAt = last });

        var entry = run.Messages.Single().News.Entries.Single();
        Assert.That((entry.Count, entry.Since, entry.LastAt),
            Is.EqualTo((2, (DateTimeOffset?)first, (DateTimeOffset?)last)));
    }

    /// <summary>Once the person has seen it, nothing in it is counted a second time.</summary>
    [Test]
    public void ATextThatWasShown_IsNotCountedAgain()
    {
        var run = new DoorRun();
        run.Give(0, RadarNoticed);
        run.GiveHeld(5, RadarNoticed);
        run.Give(8, RadarNoticed);
        run.Through(700);

        Assert.That(run.Messages.Select(message => message.News.Entries.Single().Count), Is.EqualTo((int[])[2, 1]));
    }

    /// <summary>A loss that still waits and then ends is told in one sentence, as it stands now.</summary>
    [Test]
    public void ALossThatEnds_IsSaidOnce_AndHowItStandsNow()
    {
        var run = new DoorRun();
        run.Give(0, EyeLost);
        run.GiveHeld(20, EyeHeard);

        run.ExpectLines((0, EyeLost));
        run.ExpectMessages((20, Subject.Eye, 1, EyeHeard));
    }

    /// <summary>An end that still waits is no loss of its own. Only a new loss after it is counted.</summary>
    [Test]
    public void AnEndThatWaits_AndANewLoss_CountTheNewOneAlone()
    {
        var run = new DoorRun();
        run.Give(0, EyeLost);
        run.Give(20, EyeHeard);
        run.GiveHeld(40, EyeLost);

        run.ExpectMessages((40, Subject.Eye, 1, EyeLost));
    }

    /// <summary>The pair's trouble joins the one sensor's that waits, and neither is told twice.</summary>
    [Test]
    public void BothSensorsLost_WhileOneStillWaits_AreOneMessage()
    {
        var run = new DoorRun();
        run.Give(0, RadarLost);
        run.GiveHeld(5, MotionLost);
        run.GiveHeld(9, MotionHeard);
        run.GiveHeld(9, RadarHeard);

        (Subject, int, EyeNews)[] expected =
            [(Subject.BothLost, 1, BothHeard), (Subject.RadarLost, 1, RadarHeard)];
        Assert.That(run.Messages[^1].News.Entries.Select(entry => (entry.About, entry.Count, entry.Now)),
            Is.EqualTo(expected));
    }

    /// <summary>A photo that opened keeps its own line, and takes its movement out of the text that waits.</summary>
    [Test]
    public void APhotoThatOpened_LeavesTheCount()
    {
        var run = new DoorRun();
        var walk = run.Give(0, BothNoticed);
        run.GiveHeld(3, RadarNoticed);
        run.GiveHeld(4, PhotoOpened, walk);

        run.ExpectLines((0, BothNoticed), (4, PhotoOpened));
        ExpectLast(run, (Subject.Radar, 1));
    }

    /// <summary>What both noticed stays counted, also when a failed photo's line never came out.</summary>
    [Test]
    public void AFailedPhotosLine_GivesItsMovementBack()
    {
        var run = new DoorRun();
        run.Give(0, BothNoticed);
        var walk = run.Give(5, BothNoticed);
        run.Give(8, PhotoMissing, walk);
        run.GiveHeld(9, PhotoMissing);

        ExpectLast(run, (Subject.Photos, 2), (Subject.Both, 1));
    }

    /// <summary>What quiet stops isn't told any more, also when it was on its way already.</summary>
    [Test]
    public void Quiet_DropsWhatWaited_ButNeverALostEye()
    {
        var run = new DoorRun();
        run.Give(0, EyeLost);
        run.GiveHeld(1, RadarNoticed);
        run.QuietHeld(2);

        ExpectLast(run, (Subject.Eye, 1));
    }

    /// <summary>The person read it just as the new text came, so only what is new is left to tell.</summary>
    [Test]
    public void ATextShownJustThen_LeavesOnlyTheNew()
    {
        var run = new DoorRun();
        run.Give(0, EyeLost);
        run.GiveHeld(20, RadarNoticed);
        run.GiveHeld(25, EyeHeard);

        var rest = run.Door.Rest();

        Assert.That(rest?.Entries.Select(entry => (entry.About, entry.Count, entry.Now)),
            Is.EqualTo(((Subject, int, EyeNews)[])[(Subject.Eye, 0, EyeHeard)]));
        int told = run.Messages.Count;
        run.Through(1300);
        Assert.That(run.Messages, Has.Count.EqualTo(told), "Nothing of it is left for a later message.");
    }

    /// <summary>Time alone leaves a text that waits as it is, until something else is due to join it.</summary>
    [Test]
    public void TimeAlone_LeavesTheTextAlone_UntilMoreIsDue()
    {
        var run = new DoorRun();
        run.Give(0, RadarNoticed);
        run.Give(5, RadarNoticed);
        run.Give(300, MotionNoticed);
        run.ThroughHeld(604);
        Assert.That(run.Messages, Is.Empty);

        run.ThroughHeld(605);
        ExpectLast(run, (Subject.Motion, 1), (Subject.Radar, 1));
    }

    /// <summary>What can't be heard is known by its name, and only while that lasts.</summary>
    [Test]
    public void WhatCantBeHeard_HasItsName()
    {
        var run = new DoorRun();
        Assert.That(run.Door.CantHear, Is.Null);
        run.Give(0, RadarLost);
        Assert.That(run.Door.CantHear, Is.Null, "One sensor of two is told by its own line.");
        run.Give(1, MotionLost);
        Assert.That(run.Door.CantHear, Is.EqualTo(BothLost));
        run.Give(2, EyeLost);
        Assert.That(run.Door.CantHear, Is.EqualTo(EyeLost));

        var single = new DoorRun();
        single.Give(0, OnlyRadarLost);
        Assert.That(single.Door.CantHear, Is.EqualTo(OnlyRadarLost));
        single.Give(1, OnlyRadarHeard);
        Assert.That(single.Door.CantHear, Is.Null);
    }

    /// <summary>The last text holds exactly these numbers, and nothing else.</summary>
    private static void ExpectLast(DoorRun run, params (Subject About, int Count)[] expected)
    {
        Assert.That(run.Messages, Is.Not.Empty);
        Assert.That(run.Messages[^1].News.Entries.Select(entry => (entry.About, entry.Count)), Is.EqualTo(expected));
    }
}
