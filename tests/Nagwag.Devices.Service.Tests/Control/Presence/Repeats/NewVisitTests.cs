using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.State;
using static Nagwag.Devices.Service.Control.Presence.PresenceChange;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Repeats;

/// <summary>
/// When somebody who comes in the same state is a new visit: once the last one was said to be gone, or by time where
/// nobody can be said to be gone.
/// </summary>
public sealed class NewVisitTests
{
    /// <summary>When the state in each test began.</summary>
    private static readonly DateTimeOffset Start = new(2026, 12, 7, 21, 0, 0, TimeSpan.Zero);

    private static readonly StateTicket State = new(2, OperatingState.Fault, Start, CancellationToken.None, Look: 1);

    /// <summary>The radar, as the register holds it down.</summary>
    private static readonly PartHealth RadarDown =
        new(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse);

    /// <summary>The motion sensor, as the register holds it down.</summary>
    private static readonly PartHealth MotionDown =
        new(DevicePart.HeatSensor, PartCondition.Unavailable, PartReason.BadReadings);

    private PresenceEdges _edges = null!;

    /// <summary>Fresh edges for each test, on the controller's default numbers.</summary>
    [SetUp]
    public void SetUp() => _edges = new PresenceEdges(new ControllerOptions());

    /// <summary>
    /// With both sensors read, a sighting ten seconds after the last is the same visit, since nobody was said to be
    /// gone yet, and one half a second later is a new one.
    /// </summary>
    [TestCase(10, false)]
    [TestCase(10.5, true)]
    public void TheNextSighting_IsANewVisit_OnlyOnceGoneWasSaid(double after, bool isNew)
    {
        var first = Observe(0.5, Both(seen: true));
        var quiet = Readings(1, after, Both(seen: false));
        var next = Observe(0.5 + after, Both(seen: true));

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(new[] { Sensed }));
            Assert.That(quiet.Contains(Gone), Is.EqualTo(isNew));
            Assert.That(next, Is.EqualTo(isNew ? new[] { Sensed } : []));
        });
    }

    /// <summary>With the motion sensor broken, the radar alone tells two movements a minute apart as two.</summary>
    [Test]
    public void WithTheMotionSensorBroken_AMinuteApart_AreTwoVisits()
    {
        var said = Observe(0.5, RadarAlone(seen: true)).ToList();
        said.AddRange(Readings(1, 60, RadarAlone(seen: false)));
        said.AddRange(Observe(60.5, RadarAlone(seen: true)));

        Assert.That(said, Is.EqualTo(new[] { Sensed, Left, Gone, Sensed }));
    }

    /// <summary>
    /// With the radar broken, two movements a minute apart are one visit, and nobody is said to be gone, since a quiet
    /// motion sensor may stand before somebody who stands still.
    /// </summary>
    [Test]
    public void WithTheRadarBroken_AMinuteApart_AreOneVisit_AndNobodyIsGone()
    {
        var said = Observe(0.5, MotionAlone(felt: true)).ToList();
        said.AddRange(Readings(1, 60, MotionAlone(felt: false)));
        said.AddRange(Observe(60.5, MotionAlone(felt: true)));

        Assert.That(said, Is.EqualTo(new[] { Sensed }));
    }

    /// <summary>
    /// With the radar broken, a movement every minute is said every second minute: each sighting in between doesn't
    /// start the two minutes again, or whoever comes would be hidden for as long as the movements go on.
    /// </summary>
    [Test]
    public void WithTheRadarBroken_AMovementEveryMinute_IsSaidEveryTwoMinutes()
    {
        var saidAt = new List<int>();
        for (var minute = 0; minute <= 10; minute++)
        {
            var second = 0.5 + minute * 60;
            if (Observe(second, MotionAlone(felt: true)).Contains(Sensed))
                saidAt.Add(minute);
            Readings(second + 0.5, second + 59.5, MotionAlone(felt: false));
        }

        Assert.That(saidAt, Is.EqualTo(new[] { 0, 2, 4, 6, 8, 10 }));
    }

    /// <summary>
    /// With the window for gone set to five minutes, two movements two minutes apart are still two visits: a longer
    /// window never makes the camera notice less.
    /// </summary>
    [Test]
    public void WithAWindowOfFiveMinutes_TwoMinutesApart_AreTwoVisits()
    {
        _edges = new PresenceEdges(new ControllerOptions { CorroborationWindow = TimeSpan.FromMinutes(5) });

        var said = Observe(0.5, Both(seen: true)).ToList();
        said.AddRange(Readings(1, 120, Both(seen: false)));
        said.AddRange(Observe(120.5, Both(seen: true)));

        Assert.That(said, Is.EqualTo(new[] { Sensed, Sensed }));
    }

    /// <summary>
    /// With the radar broken, two visits three minutes apart are both said, though the clock is set back between them:
    /// by 90 seconds, which leaves the first seeming too recent, or by an hour, which leaves it in the future.
    /// </summary>
    [TestCase(90)]
    [TestCase(3600)]
    public void WithTheRadarBroken_AClockSetBackBetweenTwoVisits_HidesNeither(double by)
    {
        var first = Observe(0.5, MotionAlone(felt: true));
        Readings(1, 60, MotionAlone(felt: false));

        var quiet = Readings(60.5 - by, 180 - by, MotionAlone(felt: false));
        var second = Observe(180.5 - by, MotionAlone(felt: true));

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(new[] { Sensed }));
            Assert.That(quiet, Is.Empty);
            Assert.That(second, Is.EqualTo(new[] { Sensed }));
        });
    }

    /// <summary>
    /// With the radar broken, two visits three minutes apart are both said, though the clock is set an hour forward
    /// between them, as a wrong clock is when it is set right.
    /// </summary>
    [Test]
    public void WithTheRadarBroken_AClockSetForwardBetweenTwoVisits_HidesNeither()
    {
        const double by = 3600;
        var first = Observe(0.5, MotionAlone(felt: true));
        Readings(1, 60, MotionAlone(felt: false));

        var quiet = Readings(60.5 + by, 180 + by, MotionAlone(felt: false));
        var second = Observe(180.5 + by, MotionAlone(felt: true));

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(new[] { Sensed }));
            Assert.That(quiet, Is.Empty);
            Assert.That(second, Is.EqualTo(new[] { Sensed }));
        });
    }

    /// <summary>The changes one reading makes, this many seconds after the state began.</summary>
    private IReadOnlyList<PresenceChange> Observe(double second, PresenceReply reading) =>
        _edges.Observe(State, Start.AddSeconds(second), reading);

    /// <summary>
    /// The same reading every half second, the sampler's pace, from one time to another, both included, and every
    /// change they make, in order.
    /// </summary>
    private List<PresenceChange> Readings(double from, double to, PresenceReply reading)
    {
        var said = new List<PresenceChange>();
        for (var second = from; second <= to; second += 0.5)
            said.AddRange(Observe(second, reading));
        return said;
    }

    /// <summary>Both sensors read: the radar sees someone four metres away or nobody, and nothing warm moves.</summary>
    private static PresenceReply Both(bool seen) => new(RadarSays(seen), new HeatReading(false), [], [], []);

    /// <summary>The motion sensor is left out, down, and the radar sees someone four metres away or nobody.</summary>
    private static PresenceReply RadarAlone(bool seen) => new(RadarSays(seen), null, [MotionDown], [], []);

    /// <summary>The radar is left out, down, and the motion sensor feels someone or not.</summary>
    private static PresenceReply MotionAlone(bool felt) => new(null, new HeatReading(felt), [RadarDown], [], []);

    /// <summary>The radar's half: someone four metres away, past the zone, or nobody.</summary>
    private static RadarReading RadarSays(bool seen) => new(seen, seen ? 4 : 0);
}
