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
