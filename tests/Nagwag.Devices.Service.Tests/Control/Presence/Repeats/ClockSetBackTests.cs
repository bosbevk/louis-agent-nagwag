using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.State;
using static Nagwag.Devices.Service.Control.Presence.PresenceChange;
using static Nagwag.Devices.Service.Tests.Control.Presence.PresenceEdgesTests;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Repeats;

/// <summary>
/// A clock set back hides no visit: the next sighting is a new one, and the quiet so far keeps its length, so gone and
/// left come one reading late.
/// </summary>
public class ClockSetBackTests
{
    /// <summary>How far a clock is set back, in seconds.</summary>
    private const double AnHour = 3600;

    private PresenceEdges _edges = null!;

    /// <summary>Fresh edges for each test, on the controller's default numbers.</summary>
    [SetUp]
    public void SetUp() => _edges = new PresenceEdges(new ControllerOptions());

    /// <summary>
    /// A clock set back just before a quiet is long enough leaves gone and left one reading to wait, not a whole
    /// window.
    /// </summary>
    [Test]
    public void AClockSetBackLateInAQuiet_SaysGoneOneReadingLater()
    {
        ReadTimed(0.5, 2, Radar(2));

        var before = ReadTimed(2.5, 11.5, Nobody());
        var after = ReadTimed(10.75, 30.75, Nobody());

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.Empty);
            Assert.That(after, Is.EqualTo(new[] { new TimedChange(11.25, Gone), new TimedChange(11.25, Left) }));
        });
    }

    /// <summary>
    /// A clock set back an hour in the quiet after a visit keeps the quiet so far, so gone and left come one reading
    /// later than they would have.
    /// </summary>
    [Test]
    public void AClockSetBackAfterAVisit_KeepsTheQuietSoFar()
    {
        _edges.Observe(First, At(1), Radar(2));
        Readings(First, 1.5, 5, Nobody());

        var early = Readings(First, 5.5 - AnHour, 11 - AnHour, Nobody());
        var onTime = _edges.Observe(First, At(11.5 - AnHour), Nobody());

        Assert.Multiple(() =>
        {
            Assert.That(early, Is.Empty);
            Assert.That(onTime, Is.EqualTo(new[] { Gone, Left }));
        });
    }

    /// <summary>A clock set back twice in one quiet costs one reading each time.</summary>
    [Test]
    public void TwoClockSetBacksInOneQuiet_CostOneReadingEach()
    {
        ReadTimed(1, 1, Radar(2));

        var first = ReadTimed(1.5, 4, Nobody());
        var second = ReadTimed(2.5, 5, Nobody());
        var third = ReadTimed(3.5, 30, Nobody());

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.Empty);
            Assert.That(second, Is.Empty);
            Assert.That(third, Is.EqualTo(new[] { new TimedChange(8, Gone), new TimedChange(8, Left) }));
        });
    }

    /// <summary>
    /// The first reading after a clock is set back may be one nothing counted in: the window starts again there, as at
    /// any other time.
    /// </summary>
    [Test]
    public void AnUnreadableReadingAfterAClockSetBack_StartsTheWindowAgain()
    {
        ReadTimed(1, 1, Radar(2));

        var before = ReadTimed(1.5, 5, Nobody());
        var unreadable = ReadTimed(4.25, 4.25, NothingCounts());
        var after = ReadTimed(4.75, 30.25, Nobody());

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.Empty);
            Assert.That(unreadable, Is.Empty);
            Assert.That(after, Is.EqualTo(new[] { new TimedChange(14.25, Gone), new TimedChange(14.25, Left) }));
        });
    }

    /// <summary>
    /// Two visits three minutes apart are both said, though the clock is set back between them, by more than the time
    /// between the visits or by less.
    /// </summary>
    [TestCase(60, 3600)]
    [TestCase(60, 90)]
    [TestCase(120, 90)]
    public void AClockSetBackBetweenTwoVisits_HidesNeither(double setBackAt, double by)
    {
        _edges.Observe(First, At(0.5), Radar(4));
        Readings(First, 1, setBackAt, Nobody());

        var quiet = Readings(First, setBackAt + 0.5 - by, 180 - by, Nobody());
        var second = _edges.Observe(First, At(180.5 - by), Radar(4));

        Assert.Multiple(() =>
        {
            Assert.That(quiet, Has.No.Member(Sensed));
            Assert.That(second, Is.EqualTo(new[] { Sensed }));
        });
    }

    /// <summary>
    /// A clock set back between a state's start and its first reading leaves that start in the future: the window
    /// counts from the first reading instead.
    /// </summary>
    [Test]
    public void AClockSetBackBeforeAStatesFirstReading_CountsTheWindowFromThatReading()
    {
        var early = Readings(First, 0.5 - AnHour, 10 - AnHour, Nobody());
        var onTime = _edges.Observe(First, At(10.5 - AnHour), Nobody());

        Assert.Multiple(() =>
        {
            Assert.That(early, Is.Empty);
            Assert.That(onTime, Is.EqualTo(new[] { Gone, Left }));
        });
    }

    /// <summary>
    /// Somebody who stays in the zone while the clock is set back is said to be sensed once more, and nothing else is
    /// said again.
    /// </summary>
    [Test]
    public void AClockSetBackWhileSomeoneStays_SaysOnlySensedOnceMore()
    {
        var before = Readings(First, 0.5, 5, Radar(2));

        var firstAfter = _edges.Observe(First, At(5.5 - AnHour), Radar(2));
        var later = Readings(First, 6 - AnHour, 60 - AnHour, Radar(2));

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.EqualTo(new[] { Sensed, InZone }));
            Assert.That(firstAfter, Is.EqualTo(new[] { Sensed }));
            Assert.That(later, Is.Empty);
        });
    }

    /// <summary>The same reading every half second in the first state, and every change they make, in order.</summary>
    private List<PresenceChange> Readings(StateTicket ticket, double from, double to, PresenceReply reading) =>
        PresenceEdgesTests.Readings(_edges, ticket, from, to, reading);

    /// <summary>
    /// The same reading every half second from one time to another, both included, and every change they make, each
    /// with the time of the reading that made it.
    /// </summary>
    private List<TimedChange> ReadTimed(double from, double to, PresenceReply reading)
    {
        var said = new List<TimedChange>();
        for (var seconds = from; seconds <= to; seconds += 0.5)
        {
            var changes = _edges.Observe(First, At(seconds), reading);
            said.AddRange(changes.Select(change => new TimedChange(seconds, change)));
        }

        return said;
    }

    /// <summary>A change, and how many seconds after the first state began the reading that made it was.</summary>
    private sealed record TimedChange(double Seconds, PresenceChange Change);
}
