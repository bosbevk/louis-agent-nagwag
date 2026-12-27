using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.State;
using static Nagwag.Devices.Service.Control.Presence.PresenceChange;
using static Nagwag.Devices.Service.Tests.Control.Presence.PresenceEdgesTests;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Repeats;

/// <summary>
/// Leaving the door ends a visit, once the board has confirmed anybody: the radar counted ten seconds with nobody
/// within three metres, and whoever is in view at the next reading is a new visit.
/// </summary>
public sealed class LeavingTheDoorTests
{
    /// <summary>The first state, after the board has confirmed somebody.</summary>
    private static readonly StateTicket Confirmed = First with { HasConfirmed = true };

    private PresenceEdges _edges = null!;

    /// <summary>Fresh edges for each test, on the controller's default numbers.</summary>
    [SetUp]
    public void SetUp() => _edges = new PresenceEdges(new ControllerOptions());

    /// <summary>
    /// Somebody at the door who steps back and stays in view has left after ten seconds, and is a new visit at the
    /// reading after it, once and no more.
    /// </summary>
    [Test]
    public void SomebodyWhoStepsBack_IsANewVisit_OneReadingAfterTheyLeft()
    {
        var said = ReadTimed(1, 1, Radar(2));
        said.AddRange(ReadTimed(1.5, 11, Radar(4)));
        var asTheyLeft = _edges.Visit;
        said.AddRange(ReadTimed(11.5, 71.5, Radar(4)));

        (double, PresenceChange)[] expected = [(1, Sensed), (1, InZone), (11, Left), (11.5, Sensed)];
        Assert.Multiple(() =>
        {
            Assert.That(said, Is.EqualTo(expected));
            Assert.That(asTheyLeft, Is.EqualTo(1));
            Assert.That(_edges.Visit, Is.EqualTo(2));
        });
    }

    /// <summary>
    /// While the board has confirmed nobody, somebody who steps back from the door has left it and stays one visit.
    /// </summary>
    [Test]
    public void SomebodyWhoStepsBack_StaysOneVisit_WhileNobodyWasConfirmed()
    {
        var said = ReadTimed(1, 1, Radar(2), First);
        said.AddRange(ReadTimed(1.5, 71.5, Radar(4), First));

        (double, PresenceChange)[] expected = [(1, Sensed), (1, InZone), (11, Left)];
        Assert.Multiple(() =>
        {
            Assert.That(said, Is.EqualTo(expected));
            Assert.That(_edges.Visit, Is.EqualTo(1));
        });
    }

    /// <summary>Somebody who was never near the door hasn't left it, so they stay one visit.</summary>
    [Test]
    public void SomebodyNeverClose_StaysOneVisit()
    {
        var said = ReadTimed(0.5, 60.5, Radar(4));

        Assert.Multiple(() =>
        {
            Assert.That(TimesOfSensed(said), Is.EqualTo(new[] { 0.5 }));
            Assert.That(_edges.Visit, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A clock set back makes whoever is in view a new visit at once, and leaves the ten seconds away from the door
    /// one reading longer, no more, though a new state began in them.
    /// </summary>
    [Test]
    public void AClockSetBackAwayFromTheDoor_KeepsTheTimeSoFar_ThroughANewState()
    {
        var next = Confirmed with { Generation = 3, State = OperatingState.Detection, Since = At(3) };
        ReadTimed(1, 1, Radar(2));
        ReadTimed(1.5, 3, Radar(4));
        ReadTimed(3.5, 5, Radar(4), next);

        // The next reading would be at 5.5 seconds, and the clock was set back a second and a quarter.
        var after = ReadTimed(4.25, 30.25, Radar(4), next);

        Assert.That(TimesOfSensed(after), Is.EqualTo(new[] { 4.25, 10.75 }));
    }

    /// <summary>
    /// With the radar out nobody knows how far somebody is, so somebody the motion sensor goes on feeling hasn't left
    /// the door.
    /// </summary>
    [Test]
    public void ARadarThatIsOut_EndsNoVisitAtTheDoor()
    {
        var movement = new PresenceReply(null, new HeatReading(true), [], [], []);
        ReadTimed(0.5, 4.5, Radar(2));

        var after = ReadTimed(5, 65, movement);

        Assert.Multiple(() =>
        {
            Assert.That(after, Is.Empty);
            Assert.That(_edges.Visit, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// The same reading every half second from one time to another, both included, and every change they make, each
    /// with the time of the reading that made it, in this state or the first after somebody was confirmed.
    /// </summary>
    private List<(double Seconds, PresenceChange Change)> ReadTimed(
        double from, double to, PresenceReply reading, StateTicket? state = null)
    {
        var said = new List<(double, PresenceChange)>();
        for (var seconds = from; seconds <= to; seconds += 0.5)
            foreach (var change in _edges.Observe(state ?? Confirmed, At(seconds), reading))
                said.Add((seconds, change));
        return said;
    }

    /// <summary>When somebody was said to be sensed, in order.</summary>
    private static IEnumerable<double> TimesOfSensed(IEnumerable<(double Seconds, PresenceChange Change)> said) =>
        said.Where(change => change.Change == Sensed).Select(change => change.Seconds);
}
