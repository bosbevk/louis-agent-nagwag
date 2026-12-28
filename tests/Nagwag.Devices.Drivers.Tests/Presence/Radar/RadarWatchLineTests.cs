using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;
using static Nagwag.Devices.Drivers.Tests.Presence.Radar.RadarFeed;

namespace Nagwag.Devices.Drivers.Tests.Presence.Radar;

/// <summary>
/// What the radar's line adds to its frames: a line at odds with them past the bound is a fault, and someone is there
/// when the frames or the line say so.
/// </summary>
public sealed class RadarWatchLineTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);
    private static readonly PartHealth Ok = PartHealth.Ok(DevicePart.Radar);
    private static readonly PartHealth NoResponse = Unavailable(PartReason.NoResponse);
    private static readonly PartHealth BadReadings = Unavailable(PartReason.BadReadings);

    /// <summary>The line and the frames disagreeing for the bound is fine, and a tick longer is bad readings.</summary>
    [Test]
    public void TheLineAndTheFramesDisagreeingPastTheBound_GivesBadReadings()
    {
        var radar = new RadarFeed(Limits());
        radar.Out(false, S(0.5));
        radar.Up(S(1));

        radar.Out(true, S(1.5));
        radar.Frames(S(2), S(2.5), S(3), S(3.5));
        var atTheBound = radar.Report(S(3.5));
        radar.Out(true, S(3.5) + Tick);

        Assert.That((atTheBound, radar.Report(S(3.5) + Tick), radar.Noted),
            Is.EqualTo((Ok, BadReadings,
                new[] { PresenceCause.RadarRecovered, PresenceCause.RadarCrossCheckFailed })));
    }

    /// <summary>
    /// Someone is there when the frames or the line say so: at the frame's distance, even right at the sensor, and at
    /// no distance when only the line says so.
    /// </summary>
    [Test]
    public void EitherTheFramesOrTheLine_SayingSomeone_IsSomeone()
    {
        var radar = new RadarFeed(Limits());
        radar.Out(false, S(0.5));
        radar.Up(S(1));
        var readings = new List<RadarReading> { radar.Reading(S(1)) };

        radar.Frame(S(1.1), RadarTargetState.Moving, 150);
        readings.Add(radar.Reading(S(1.1)));
        radar.Frame(S(1.2));
        radar.Out(true, S(1.3));
        readings.Add(radar.Reading(S(1.3)));
        // Someone still, right at the sensor: a distance of 0 the frame measured.
        radar.Frame(S(1.4), RadarTargetState.Still);
        readings.Add(radar.Reading(S(1.4)));

        Assert.That(readings,
            Is.EqualTo(new[]
            {
                new RadarReading(false, 0), new RadarReading(true, 1.5), new RadarReading(true, null),
                new RadarReading(true, 0)
            }));
    }

    /// <summary>
    /// With its frames gone stale, a line high is someone at no distance, and the radar stays unavailable: the line
    /// alone never makes it ok.
    /// </summary>
    [Test]
    public void TheLineHighWithTheFramesStale_IsSomeoneAtNoDistance()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));
        radar.Frame(S(1.1), RadarTargetState.MovingAndStill, 250);
        radar.Out(true, S(1.2));

        var bothSaySo = radar.Reading(S(1.2));
        var stale = radar.Reading(S(3.1));

        Assert.That((bothSaySo, stale, radar.Report(S(3.1))),
            Is.EqualTo((new RadarReading(true, 2.5), new RadarReading(true, null), NoResponse)));
    }

    /// <summary>
    /// A line fault already raised holds through a line that can't be read, however many good frames come, and
    /// clears only after the count of good frames that agree with the line once it reads again.
    /// </summary>
    [Test]
    public void ALineFault_HoldsWhileTheLineCantBeRead_AndClearsOnFramesThatAgreeWithIt()
    {
        var radar = new RadarFeed(Limits());
        radar.Out(false, S(0.5));
        radar.Up(S(1));
        radar.Out(true, S(1.5));
        radar.Frames(S(2), S(2.5), S(3), S(3.5));
        radar.Out(true, S(3.5) + Tick);
        var shown = radar.Report(S(3.6));

        radar.OutUnreadable(S(3.7));
        radar.Frames(S(3.8), S(3.9));
        radar.OutUnreadable(S(4));
        radar.Frames(S(4.1), S(4.2));
        var whileUnreadable = radar.Report(S(4.2));
        radar.Out(false, S(4.3));
        radar.Frames(S(4.4), S(4.5));
        var oneShort = radar.Report(S(4.5));
        radar.Frame(S(4.6));

        Assert.That((shown, whileUnreadable, oneShort, radar.Report(S(4.6)), radar.Noted),
            Is.EqualTo((BadReadings, BadReadings, BadReadings, Ok,
                new[]
                {
                    PresenceCause.RadarRecovered, PresenceCause.RadarCrossCheckFailed,
                    PresenceCause.RadarLineUnreadable, PresenceCause.RadarRecovered
                })));
    }

    /// <summary>
    /// A failed read of the line between two agreeing frames starts the count toward clearing a line fault again,
    /// though the line reads before the next frame, so the fault holds until the whole count follows it.
    /// </summary>
    [Test]
    public void AFailedReadBetweenFrames_StartsTheLineFaultsRecoveryCountAgain()
    {
        var radar = new RadarFeed(Limits());
        radar.Out(false, S(0.5));
        radar.Up(S(1));
        radar.Out(true, S(1.5));
        radar.Frames(S(2), S(2.5), S(3), S(3.5));
        radar.Out(true, S(3.5) + Tick);
        var shown = radar.Report(S(3.6));

        // One frame short of the three that clear it, then a read that fails and the line reading again at once.
        radar.Out(false, S(3.7));
        radar.Frames(S(3.8), S(3.9));
        radar.OutUnreadable(S(4));
        radar.Out(false, S(4.05));
        radar.Frame(S(4.1));
        var afterTheFailedRead = radar.Report(S(4.1));
        radar.Frame(S(4.2));
        var oneShort = radar.Report(S(4.2));
        radar.Frame(S(4.3));

        Assert.That((shown, afterTheFailedRead, oneShort, radar.Report(S(4.3)), radar.Noted),
            Is.EqualTo((BadReadings, BadReadings, BadReadings, Ok,
                new[]
                {
                    PresenceCause.RadarRecovered, PresenceCause.RadarCrossCheckFailed,
                    PresenceCause.RadarLineUnreadable, PresenceCause.RadarRecovered
                })));
    }

    /// <summary>
    /// Failed reads of the line never end a running disagreement: though every read after the first fails, it is fine
    /// at the bound and bad readings a tick past it, by the time alone, and noted once.
    /// </summary>
    [Test]
    public void FailedReadsInsideADisagreement_NeverEndIt()
    {
        var radar = new RadarFeed(Limits());
        radar.Out(false, S(0.5));
        radar.Up(S(1));

        // The line reads high once, and never reads again.
        radar.Out(true, S(1.5));
        radar.Frame(S(2));
        radar.OutUnreadable(S(2.5));
        radar.Frame(S(3));
        radar.OutUnreadable(S(3.5));
        var atTheBound = radar.Report(S(3.5));
        var pastIt = radar.Report(S(3.5) + Tick);
        radar.Frame(S(4));
        radar.OutUnreadable(S(4.5));

        Assert.That((atTheBound, pastIt, radar.Report(S(4.5)), radar.Noted),
            Is.EqualTo((Ok, BadReadings, BadReadings,
                new[]
                {
                    PresenceCause.RadarRecovered, PresenceCause.RadarLineUnreadable,
                    PresenceCause.RadarCrossCheckFailed
                })));
    }

    /// <summary>
    /// A line fault raised while the line can't be read clears only once a check has shown it and, after the last
    /// failed read, the count of good frames has agreed with a line that reads. With both bounds passed the
    /// disagreement is the fault, since it began first.
    /// </summary>
    [TestCase(true, PresenceCause.RadarCrossCheckFailed, PartReason.BadReadings)]
    [TestCase(false, PresenceCause.RadarLineLost, PartReason.NoResponse)]
    public void ALineFaultRaisedWhileTheLineCantBeRead_ClearsOnlyOnceShownAndAgreedWith(bool lastLevel,
        PresenceCause cause, PartReason reason)
    {
        var radar = new RadarFeed(Limits());
        radar.Out(false, S(0.5));
        radar.Up(S(1));

        // By 3.6 s both the line's last good read and its first failed one are longer ago than the bound.
        radar.Out(lastLevel, S(1.5));
        radar.OutUnreadable(S(1.55));
        radar.Frames(S(2.5), S(3), S(3.5));
        radar.OutUnreadable(S(3.6));

        // The line reads again and the whole count of frames agrees with it, but no check has shown the fault.
        radar.Out(false, S(3.7));
        radar.Frames(S(3.8), S(3.9), S(4));
        var beforeItIsShown = radar.Noted.ToArray();
        var shown = radar.Report(S(4));

        radar.OutUnreadable(S(4.1));
        radar.Frames(S(4.2), S(4.3), S(4.4));
        var whileUnreadable = radar.Report(S(4.4));
        radar.Out(false, S(4.5));
        var onTheGoodRead = radar.Report(S(4.5));
        radar.Frames(S(4.6), S(4.7));
        var oneShort = radar.Report(S(4.7));
        radar.Frame(S(4.8));

        var held = Unavailable(reason);
        PresenceCause[] raised = [PresenceCause.RadarRecovered, PresenceCause.RadarLineUnreadable, cause];
        PresenceCause[] all = [.. raised, PresenceCause.RadarLineUnreadable, PresenceCause.RadarRecovered];
        Assert.That((beforeItIsShown, radar.Noted), Is.EqualTo((raised, all)));
        Assert.That((shown, whileUnreadable, onTheGoodRead, oneShort, radar.Report(S(4.8))),
            Is.EqualTo((held, held, held, held, Ok)));
    }

    /// <summary>
    /// A disagreement whose frames go stale is no longer judged, so the radar gives its silence as the reason past the
    /// bound, and frames that come back find no old disagreement waiting. The line still can't be read, so it is lost
    /// once that has lasted the bound.
    /// </summary>
    [Test]
    public void ADisagreementWhoseFramesGoStale_GivesNoResponse_AndEnds()
    {
        var radar = new RadarFeed(Limits());
        radar.Out(false, S(0.5));
        radar.Up(S(1));

        // The last frame is half a second older than the disagreement, so it goes stale before the bound passes.
        radar.Out(true, S(1.5));
        radar.OutUnreadable(S(2));
        radar.OutUnreadable(S(3));
        var pastTheBound = radar.Report(S(3.6));
        radar.Frames(S(3.7), S(3.8), S(3.9));
        var framesBack = radar.Report(S(3.9));
        radar.OutUnreadable(S(4) + Tick);

        Assert.That((pastTheBound, framesBack, radar.Report(S(4) + Tick), radar.Noted),
            Is.EqualTo((NoResponse, Ok, NoResponse,
                new[]
                {
                    PresenceCause.RadarRecovered, PresenceCause.RadarLineUnreadable, PresenceCause.RadarSilent,
                    PresenceCause.RadarRecovered, PresenceCause.RadarLineLost
                })));
    }

    /// <summary>
    /// Frames that go stale and come back before the line is read again start a disagreement of their own, so its
    /// bound counts from the first of them, and the silence between is still noted.
    /// </summary>
    [Test]
    public void FramesBackAfterAStaleGapBetweenTwoReads_StartTheDisagreementAgain()
    {
        var radar = new RadarFeed(Limits());
        radar.Out(false, S(0.5));
        radar.Up(S(1));

        // The disagreement starts at 1.5 s, and the last frame goes stale at 3 s with no read of the line in the gap.
        radar.Out(true, S(1.5));
        radar.Frames(S(3.2), S(4.2), S(5));
        var atTheNewBound = radar.Report(S(5.2));
        radar.Out(true, S(5.2) + Tick);

        Assert.That((atTheNewBound, radar.Report(S(5.2) + Tick), radar.Noted),
            Is.EqualTo((NoResponse, BadReadings,
                new[]
                {
                    PresenceCause.RadarRecovered, PresenceCause.RadarSilent, PresenceCause.RadarCrossCheckFailed
                })));
    }

    /// <summary>
    /// Frames that come to see someone don't end a disagreement while the line can't be read, since only a read that
    /// agrees does: the radar is bad readings past the bound, but it still says someone is there.
    /// </summary>
    [Test]
    public void FramesThatComeToSeeSomeone_WhileTheLineCantBeRead_DontEndTheDisagreement()
    {
        var radar = new RadarFeed(Limits());
        radar.Out(false, S(0.5));
        radar.Up(S(1));

        radar.Out(true, S(1.5));
        radar.OutUnreadable(S(2));
        radar.Frame(S(2.5), RadarTargetState.Moving, 150);
        radar.OutUnreadable(S(3));
        radar.Frame(S(3.4), RadarTargetState.Moving, 150);
        var atTheBound = radar.Report(S(3.5));
        radar.OutUnreadable(S(3.5) + Tick);

        Assert.That((atTheBound, radar.Report(S(3.5) + Tick), radar.Reading(S(3.5) + Tick)),
            Is.EqualTo((Ok, BadReadings, new RadarReading(true, 1.5))));
    }

    /// <summary>
    /// A failed read inside the bound gives no fault, but one past it, straight after a read that still disagreed,
    /// gives bad readings at that read, noted once and before the new spell of failed reads.
    /// </summary>
    [Test]
    public void AFailedReadPastTheBound_AfterAReadThatDisagreed_GivesBadReadingsAtOnce()
    {
        var radar = new RadarFeed(Limits());
        radar.Out(false, S(0.5));
        radar.Up(S(1));

        radar.Out(true, S(1.5));
        radar.Frame(S(2));
        radar.OutUnreadable(S(2.5));
        var insideTheBound = radar.Report(S(2.5));
        radar.Out(true, S(3));
        radar.Frame(S(3.2));
        radar.OutUnreadable(S(3.5) + Tick);
        var pastTheBound = radar.Report(S(3.5) + Tick);
        radar.OutUnreadable(S(4));

        Assert.That((insideTheBound, pastTheBound, radar.Noted),
            Is.EqualTo((Ok, BadReadings,
                new[]
                {
                    PresenceCause.RadarRecovered, PresenceCause.RadarLineUnreadable,
                    PresenceCause.RadarCrossCheckFailed, PresenceCause.RadarLineUnreadable
                })));
    }

    /// <summary>
    /// After a failed read, a read of the line that agrees with the frames ends the disagreement, so a new one counts
    /// its bound from its own start.
    /// </summary>
    [Test]
    public void AnAgreeingReadAfterAFailedOne_EndsTheDisagreement()
    {
        var radar = new RadarFeed(Limits());
        radar.Out(false, S(0.5));
        radar.Up(S(1));

        radar.Out(true, S(1.5));
        radar.Frame(S(2));
        radar.OutUnreadable(S(2.5));
        radar.Frame(S(3));
        radar.Out(false, S(3));
        radar.Out(true, S(3.5));
        radar.Frames(S(4), S(4.5), S(5));
        radar.Out(true, S(5.5));

        Assert.That(radar.Report(S(5.5)), Is.EqualTo(Ok));
    }

    /// <summary>
    /// Failed reads of a line that agreed until then start no disagreement, but the line is lost a tick past the bound
    /// from the first of them, by the time alone: no response, noted once, though good frames keep coming.
    /// </summary>
    [Test]
    public void FailedReadsPastTheBound_LoseTheLine()
    {
        var radar = new RadarFeed(Limits());
        radar.Out(false, S(0.5));
        radar.Up(S(1));

        radar.OutUnreadable(S(1.5));
        radar.Frame(S(2));
        radar.OutUnreadable(S(2.5));
        radar.Frame(S(3));
        var atTheBound = radar.Report(S(3.5));
        var byTheTimeAlone = (radar.HealthAt(S(3.5) + Tick), radar.Report(S(3.5) + Tick));
        radar.Frame(S(4));
        radar.OutUnreadable(S(4.5));

        PresenceCause[] noted =
            [PresenceCause.RadarRecovered, PresenceCause.RadarLineUnreadable, PresenceCause.RadarLineLost];
        Assert.That((atTheBound, byTheTimeAlone, radar.Report(S(4.5)), radar.Noted),
            Is.EqualTo((Ok, (NoResponse, NoResponse), NoResponse, noted)));
        Assert.That(PresenceCause.RadarLineLost.Wire(), Is.EqualTo("radar_line_lost"));
    }

    /// <summary>A line that never read is lost the same way, its first failed read starting the run.</summary>
    [Test]
    public void ALineThatNeverRead_IsLostPastTheBound()
    {
        var radar = new RadarFeed(Limits());
        radar.OutUnreadable(S(0.5));
        radar.Up(S(1));
        radar.Frame(S(2));

        var atTheBound = radar.Report(S(2.5));
        radar.OutUnreadable(S(2.5) + Tick);

        Assert.That((atTheBound, radar.Report(S(2.5) + Tick), radar.Noted),
            Is.EqualTo((Ok, NoResponse,
                new[]
                {
                    PresenceCause.RadarLineUnreadable, PresenceCause.RadarRecovered, PresenceCause.RadarLineLost
                })));
    }

    /// <summary>
    /// A read of the line that begins and never ends loses the line a tick past the bound, by the time alone and noted
    /// once, whether or not the line ever read before. Once it answers, it clears as any lost line does.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public void AReadThatNeverEnds_LosesTheLinePastTheBound(bool readBefore)
    {
        var radar = new RadarFeed(Limits());
        if (readBefore) radar.Out(false, S(0.5));
        radar.Up(S(1));

        radar.OutAsked(S(1.5));
        radar.Frames(S(2), S(3));
        var atTheBound = radar.Report(S(3.5));
        var byTheTimeAlone = (radar.HealthAt(S(3.5) + Tick), radar.Report(S(3.5) + Tick));
        radar.Frames(S(3.6), S(3.7), S(3.8));
        var stillHung = radar.Report(S(3.8));

        radar.Out(false, S(4));
        radar.Frames(S(4.1), S(4.2));
        var oneShort = radar.Report(S(4.2));
        radar.Frame(S(4.3));

        Assert.That((atTheBound, byTheTimeAlone, stillHung, oneShort, radar.Report(S(4.3)), radar.Noted),
            Is.EqualTo((Ok, (NoResponse, NoResponse), NoResponse, NoResponse, Ok,
                new[] { PresenceCause.RadarRecovered, PresenceCause.RadarLineLost, PresenceCause.RadarRecovered })));
    }

    /// <summary>
    /// A line that is asked again and again and answers each time is never lost, since each answer ends its own ask.
    /// </summary>
    [Test]
    public void ReadsThatEnd_NeverLoseTheLine()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));

        for (var at = 1.5; at <= 6; at += 0.5)
        {
            radar.OutAsked(S(at));
            radar.Out(false, S(at) + Tick);
            radar.Frame(S(at + 0.1));
        }

        Assert.That((radar.Report(S(6.2)), radar.Noted), Is.EqualTo((Ok, new[] { PresenceCause.RadarRecovered })));
    }

    /// <summary>
    /// A good read inside the bound ends a run of failed reads, so the next one counts from its own first failure.
    /// </summary>
    [Test]
    public void AGoodReadInsideTheBound_EndsTheRunOfFailedReads()
    {
        var radar = new RadarFeed(Limits());
        radar.Out(false, S(0.5));
        radar.Up(S(1));

        radar.OutUnreadable(S(1.5));
        radar.Frames(S(2), S(3));
        radar.Out(false, S(3.4));
        radar.OutUnreadable(S(3.6));
        radar.Frames(S(4), S(5));
        radar.OutUnreadable(S(5.6));

        Assert.That((radar.Report(S(5.6)), radar.Noted),
            Is.EqualTo((Ok,
                new[]
                {
                    PresenceCause.RadarRecovered, PresenceCause.RadarLineUnreadable,
                    PresenceCause.RadarLineUnreadable
                })));
    }

    /// <summary>
    /// A spell of failed reads of the line is noted once, on its first, and a good read then a new failure is a new
    /// spell.
    /// </summary>
    [Test]
    public void EachSpellTheLineCantBeRead_IsNotedOnce()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));

        radar.OutUnreadable(S(1.1));
        radar.OutUnreadable(S(1.2));
        radar.OutUnreadable(S(1.3));
        var afterThree = radar.Noted.ToArray();
        radar.Out(false, S(1.4));
        radar.OutUnreadable(S(1.5));

        Assert.That((afterThree, radar.Noted),
            Is.EqualTo((new[] { PresenceCause.RadarRecovered, PresenceCause.RadarLineUnreadable },
                new[]
                {
                    PresenceCause.RadarRecovered, PresenceCause.RadarLineUnreadable,
                    PresenceCause.RadarLineUnreadable
                })));
    }

    /// <summary>A frame that sees nobody reads as nobody at no distance, whatever distance it carries.</summary>
    [TestCase(0)]
    [TestCase(75)]
    [TestCase(600)]
    public void AFrameThatSeesNobody_IsNobody_WhateverItsDistance(int centimetres)
    {
        var radar = new RadarFeed(Limits());
        radar.Out(false, S(0.5));
        radar.Up(S(1));

        radar.Frame(S(1.1), RadarTargetState.None, centimetres);

        Assert.That(radar.Reading(S(1.1)), Is.EqualTo(new RadarReading(false, 0)));
    }

    /// <summary>The radar unavailable for that reason.</summary>
    private static PartHealth Unavailable(PartReason reason) =>
        new(DevicePart.Radar, PartCondition.Unavailable, reason);
}
