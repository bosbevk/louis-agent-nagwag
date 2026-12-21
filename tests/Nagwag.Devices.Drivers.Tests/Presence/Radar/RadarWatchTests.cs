using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;
using static Nagwag.Devices.Drivers.Tests.Presence.Radar.RadarFeed;

namespace Nagwag.Devices.Drivers.Tests.Presence.Radar;

/// <summary>
/// The radar's health comes from its frames: gone quiet, garbled or busy with its noise detection is a fault, which
/// holds until enough good frames in a row; and its last frame's someone stands only until the stale age.
/// </summary>
public sealed class RadarWatchTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);
    private static readonly PartHealth Ok = PartHealth.Ok(DevicePart.Radar);
    private static readonly PartHealth NoResponse = Unavailable(PartReason.NoResponse);
    private static readonly PartHealth BadReadings = Unavailable(PartReason.BadReadings);
    private static readonly PartHealth HardwareFault = Unavailable(PartReason.HardwareFault);

    /// <summary>A radar that never sent a good frame gives no response, whatever its line or a refusal says.</summary>
    [Test]
    public void NotOneGoodFrame_GivesNoResponse_WhateverItsLineSays()
    {
        var radar = new RadarFeed(Limits());
        var neverHeard = radar.Report(S(0));

        radar.Out(true, S(1));
        radar.Refused(1, S(2));

        Assert.That((radar.Noted, neverHeard, radar.Report(S(30))),
            Is.EqualTo((Array.Empty<PresenceCause>(), NoResponse, NoResponse)));
    }

    /// <summary>The radar comes up on the count of good frames in a row, not one frame sooner.</summary>
    [Test]
    public void GoodFramesInARow_BringItUp_AtTheCount()
    {
        var radar = new RadarFeed(Limits());

        radar.Frame(S(1));
        radar.Frame(S(1.1));
        var oneShort = radar.Report(S(1.1));
        radar.Frame(S(1.2));

        Assert.That((radar.Noted, oneShort, radar.Report(S(1.2))),
            Is.EqualTo((new[] { PresenceCause.RadarRecovered }, NoResponse, Ok)));
    }

    /// <summary>
    /// With nothing refused, the radar is silent once its last good frame is the stale age old, not a tick before,
    /// and the next thing it is told notes it.
    /// </summary>
    [Test]
    public void NoGoodFrameForTheStaleAge_GivesNoResponse()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));

        var justFresh = radar.Report(S(3) - Tick);
        var stale = radar.Report(S(3));
        var unnoted = radar.Noted.ToArray();
        radar.Out(false, S(3));

        Assert.That((justFresh, stale, unnoted, radar.Noted),
            Is.EqualTo((Ok, NoResponse, new[] { PresenceCause.RadarRecovered },
                new[] { PresenceCause.RadarRecovered, PresenceCause.RadarSilent })));
    }

    /// <summary>
    /// No good frame for the stale age with a frame refused in that span is bad readings; once the refusal is the
    /// stale age old it has left the span, and the radar is only silent.
    /// </summary>
    [Test]
    public void NoGoodFrameButSomeRefused_GivesBadReadings()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));
        radar.Refused(1, S(1.5));

        var refusedInTheSpan = radar.Report(S(3));
        radar.Out(false, S(3));
        var refusedBeforeIt = radar.Report(S(3.5));
        radar.Out(false, S(3.5));

        Assert.That((refusedInTheSpan, refusedBeforeIt, radar.Noted),
            Is.EqualTo((BadReadings, NoResponse,
                new[] { PresenceCause.RadarRecovered, PresenceCause.RadarFramesRefused, PresenceCause.RadarSilent })));
    }

    /// <summary>
    /// A run of refused frames since the last good one is bad readings, and a good frame starts the run again.
    /// </summary>
    [Test]
    public void ARunOfRefusedFrames_GivesBadReadings()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));

        radar.Refused(4, S(1.1));
        var underTheRun = radar.Report(S(1.1));
        radar.Frame(S(1.2));
        radar.Refused(4, S(1.3));
        var startedAgain = radar.Report(S(1.3));
        radar.Refused(1, S(1.4));

        Assert.That((underTheRun, startedAgain, radar.Report(S(1.4)), radar.Noted),
            Is.EqualTo((Ok, Ok, BadReadings,
                new[] { PresenceCause.RadarRecovered, PresenceCause.RadarFramesRefused })));
    }

    /// <summary>
    /// A frame from the radar's noise detection is a hardware fault, which holds through good frames until the
    /// count of them in a row.
    /// </summary>
    [Test]
    public void ANoiseDetectionFrame_IsAHardwareFault_UntilTheCount()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));

        radar.Frame(S(1.1), RadarTargetState.NoiseDetecting);
        var busy = radar.Report(S(1.1));
        radar.Frame(S(1.2), RadarTargetState.NoiseDetectionSucceeded);
        radar.Frame(S(1.3));
        radar.Frame(S(1.4));
        var oneShort = radar.Report(S(1.4));
        radar.Frame(S(1.5));

        Assert.That((busy, oneShort, radar.Report(S(1.5)), radar.Noted),
            Is.EqualTo((HardwareFault, HardwareFault, Ok,
                new[]
                {
                    PresenceCause.RadarRecovered, PresenceCause.RadarNoiseDetection, PresenceCause.RadarRecovered
                })));
    }

    /// <summary>
    /// A noise detection frame never reads as nobody, so the last good frame's someone stands; nor does it keep the
    /// radar heard, so that frame stops counting at the stale age, under the fault.
    /// </summary>
    [Test]
    public void ANoiseDetectionFrame_NeitherReadsAsNobody_NorKeepsTheRadarHeard()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));
        radar.Frame(S(1.1), RadarTargetState.Moving, 150);

        radar.Frame(S(1.5), RadarTargetState.NoiseDetecting);
        var afterTheNoise = radar.Reading(S(1.5));
        radar.Frame(S(3), RadarTargetState.NoiseDetecting);
        var justFresh = radar.Reading(S(3.1) - Tick);
        var stale = radar.Reading(S(3.1));

        Assert.That((afterTheNoise, justFresh, stale, radar.Report(S(3.1))),
            Is.EqualTo((new RadarReading(true, 1.5), new RadarReading(true, 1.5), new RadarReading(false, 0),
                HardwareFault)));
    }

    /// <summary>A refused frame, or a frame at odds with the line, inside the count starts the count again.</summary>
    [Test]
    public void ARefusedOrDisagreeingFrame_StartsTheCountAgain()
    {
        var radar = new RadarFeed(Limits());
        radar.Out(false, S(0.5));
        radar.Up(S(1));
        radar.Frame(S(1.1), RadarTargetState.NoiseDetecting);

        radar.Frames(S(1.2), S(1.3));
        radar.Refused(1, S(1.35));
        radar.Frames(S(1.4), S(1.5));
        var afterTheRefusal = radar.Report(S(1.5));
        radar.Frame(S(1.6), RadarTargetState.Moving, 150);
        radar.Frames(S(1.7), S(1.8));
        var afterTheDisagreement = radar.Report(S(1.8));
        radar.Frame(S(1.9));

        Assert.That((afterTheRefusal, afterTheDisagreement, radar.Report(S(1.9)), radar.Noted),
            Is.EqualTo((HardwareFault, HardwareFault, Ok,
                new[]
                {
                    PresenceCause.RadarRecovered, PresenceCause.RadarNoiseDetection, PresenceCause.RadarRecovered
                })));
    }

    /// <summary>Each change of fault, and each recovery, is given once, however many reads follow it.</summary>
    [Test]
    public void EachChange_IsGivenOnce()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));

        radar.Out(false, S(3));
        radar.Out(false, S(3.5));
        radar.Frame(S(4), RadarTargetState.NoiseDetecting);
        radar.Frame(S(4.1), RadarTargetState.NoiseDetecting);
        radar.Report(S(4.1));
        radar.Up(S(4.4));
        radar.Frames(S(4.5), S(4.6));

        Assert.That(radar.Noted,
            Is.EqualTo(new[]
            {
                PresenceCause.RadarRecovered, PresenceCause.RadarSilent, PresenceCause.RadarNoiseDetection,
                PresenceCause.RadarRecovered
            }));
    }

    /// <summary>
    /// A fault holds through the count of good frames until a check has shown it, and the next good frame after the
    /// check clears it.
    /// </summary>
    [Test]
    public void AFault_HoldsUntilACheckHasShownIt()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));
        radar.Frame(S(1.1), RadarTargetState.NoiseDetecting);

        radar.Frames(S(1.2), S(1.3), S(1.4), S(1.5));
        var shown = radar.Report(S(1.5));
        var notedBeforeTheNext = radar.Noted.ToArray();
        radar.Frame(S(1.6));

        Assert.That((shown, notedBeforeTheNext, radar.Report(S(1.6)), radar.Noted),
            Is.EqualTo((HardwareFault, new[] { PresenceCause.RadarRecovered, PresenceCause.RadarNoiseDetection },
                Ok,
                new[]
                {
                    PresenceCause.RadarRecovered, PresenceCause.RadarNoiseDetection, PresenceCause.RadarRecovered
                })));
    }

    /// <summary>
    /// A check that showed one fault doesn't count for the next: a new reason waits for its own check.
    /// </summary>
    [Test]
    public void ANewReason_HoldsUntilACheckHasShownItToo()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));
        radar.Frame(S(1.1), RadarTargetState.NoiseDetecting);
        var shownNoise = radar.Report(S(1.1));

        radar.Frame(S(1.15));
        radar.Refused(5, S(1.2));
        radar.Frames(S(1.3), S(1.4), S(1.5), S(1.6));
        var shownRefusals = radar.Report(S(1.6));
        radar.Frame(S(1.7));

        Assert.That((shownNoise, shownRefusals, radar.Report(S(1.7)), radar.Noted),
            Is.EqualTo((HardwareFault, BadReadings, Ok,
                new[]
                {
                    PresenceCause.RadarRecovered, PresenceCause.RadarNoiseDetection,
                    PresenceCause.RadarFramesRefused, PresenceCause.RadarRecovered
                })));
    }

    /// <summary>A check that shows the radar quiet before anything else is told of it has shown that fault.</summary>
    [Test]
    public void ACheckThatShowsTheQuietFirst_HasShownIt()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));

        var quiet = radar.Report(S(3));
        radar.Up(S(3.4));

        Assert.That((quiet, radar.Report(S(3.4)), radar.Noted),
            Is.EqualTo((NoResponse, Ok,
                new[] { PresenceCause.RadarRecovered, PresenceCause.RadarSilent, PresenceCause.RadarRecovered })));
    }

    /// <summary>
    /// A lost link is noted and breaks the run of good frames a recovery counts, but is no fault of its own.
    /// </summary>
    [Test]
    public void ALostLink_IsNoted_AndBreaksTheRecoveryRun()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));
        radar.Frame(S(1.1), RadarTargetState.NoiseDetecting);
        radar.Report(S(1.1));

        radar.Frames(S(1.2), S(1.3));
        radar.LinkLost(S(1.35));
        var whileLost = radar.Report(S(1.35));
        radar.Frames(S(1.4), S(1.5));
        var twoAfter = radar.Report(S(1.5));
        radar.Frame(S(1.6));

        Assert.That((whileLost, twoAfter, radar.Report(S(1.6)), radar.Noted),
            Is.EqualTo((HardwareFault, HardwareFault, Ok,
                new[]
                {
                    PresenceCause.RadarRecovered, PresenceCause.RadarNoiseDetection, PresenceCause.RadarLinkLost,
                    PresenceCause.RadarRecovered
                })));
    }

    /// <summary>
    /// A lost link changes no health: one whose frames come back inside the stale age never stopped the watching,
    /// and one whose frames don't is quiet at the stale age, as any radar is.
    /// </summary>
    [Test]
    public void ALostLink_ChangesNoHealth_TheStaleAgeDecides()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));

        radar.LinkLost(S(1.2));
        var lost = radar.Report(S(1.2));
        radar.Frame(S(2.9));
        var back = radar.Report(S(2.9));
        radar.LinkLost(S(3));

        Assert.That((lost, back, radar.Report(S(4.9) - Tick), radar.Report(S(4.9)), radar.Noted),
            Is.EqualTo((Ok, Ok, Ok, NoResponse,
                new[] { PresenceCause.RadarRecovered, PresenceCause.RadarLinkLost, PresenceCause.RadarLinkLost })));
    }

    /// <summary>
    /// While the link is down, the last frame's someone stands until the stale age, and not a tick past it.
    /// </summary>
    [Test]
    public void WhileTheLinkIsDown_TheLastFrame_IsNeverServedPastTheStaleAge()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));
        radar.Frame(S(1.1), RadarTargetState.Moving, 150);

        radar.LinkLost(S(1.2));

        Assert.That((radar.Reading(S(3.1) - Tick), radar.Reading(S(3.1))),
            Is.EqualTo((new RadarReading(true, 1.5), new RadarReading(false, 0))));
    }

    /// <summary>A count of refused frames below none is refused, and none changes nothing.</summary>
    [Test]
    public void ARefusedCountBelowNone_IsRefused()
    {
        var radar = new RadarFeed(Limits());
        radar.Up(S(1));

        Assert.Multiple(() =>
        {
            Assert.That(() => radar.Refused(-1, S(1.1)), Throws.TypeOf<ArgumentOutOfRangeException>());
            radar.Refused(0, S(1.2));
            Assert.That((radar.Report(S(1.2)), radar.Noted),
                Is.EqualTo((Ok, new[] { PresenceCause.RadarRecovered })));
        });
    }

    /// <summary>The stale age is the one given.</summary>
    [Test]
    public void TheStaleAge_ComesFromTheLimitsGiven() =>
        Assert.That(Both(Limits(), Limits(staleAge: S(5)), radar =>
            {
                radar.Up(S(1));
                radar.Out(false, S(4));
            }),
            Is.EqualTo((new[] { PresenceCause.RadarRecovered, PresenceCause.RadarSilent },
                new[] { PresenceCause.RadarRecovered })));

    /// <summary>The run of refused frames that is a fault is the one given.</summary>
    [Test]
    public void TheRefusedRun_ComesFromTheLimitsGiven() =>
        Assert.That(Both(Limits(), Limits(refusedRunToFault: 10), radar =>
            {
                radar.Up(S(1));
                radar.Refused(5, S(1.1));
            }),
            Is.EqualTo((new[] { PresenceCause.RadarRecovered, PresenceCause.RadarFramesRefused },
                new[] { PresenceCause.RadarRecovered })));

    /// <summary>The count of good frames that clears a fault is the one given.</summary>
    [Test]
    public void TheCountToRecover_ComesFromTheLimitsGiven() =>
        Assert.That(Both(Limits(), Limits(goodFramesToRecover: 5), radar => radar.Frames(S(1), S(1.1), S(1.2))),
            Is.EqualTo((new[] { PresenceCause.RadarRecovered }, Array.Empty<PresenceCause>())));

    /// <summary>The bound the line and the frames may disagree for is the one given.</summary>
    [Test]
    public void TheCrossCheckBound_ComesFromTheLimitsGiven() =>
        Assert.That(Both(Limits(), Limits(crossCheckBound: S(5)), radar =>
            {
                radar.Out(false, S(0.5));
                radar.Up(S(1));
                radar.Out(true, S(1.5));
                radar.Frames(S(2), S(2.5), S(3), S(3.5), S(4));
                radar.Out(true, S(4));
            }),
            Is.EqualTo((new[] { PresenceCause.RadarRecovered, PresenceCause.RadarCrossCheckFailed },
                new[] { PresenceCause.RadarRecovered })));

    /// <summary>The same feed of the radar under two limits, and what each watch gave.</summary>
    private static (PresenceCause[] First, PresenceCause[] Second) Both(PresenceLimits first, PresenceLimits second,
        Action<RadarFeed> feed)
    {
        var one = new RadarFeed(first);
        var other = new RadarFeed(second);
        feed(one);
        feed(other);
        return ([.. one.Noted], [.. other.Noted]);
    }

    /// <summary>The radar unavailable for that reason.</summary>
    private static PartHealth Unavailable(PartReason reason) =>
        new(DevicePart.Radar, PartCondition.Unavailable, reason);
}
