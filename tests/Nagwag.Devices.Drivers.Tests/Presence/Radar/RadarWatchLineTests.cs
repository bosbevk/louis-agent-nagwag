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

    /// <summary>The radar unavailable for that reason.</summary>
    private static PartHealth Unavailable(PartReason reason) =>
        new(DevicePart.Radar, PartCondition.Unavailable, reason);
}
