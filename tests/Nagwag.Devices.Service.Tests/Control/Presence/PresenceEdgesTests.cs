using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.State;
using static Nagwag.Devices.Service.Control.Presence.PresenceChange;

namespace Nagwag.Devices.Service.Tests.Control.Presence;

/// <summary>
/// Someone sensed is said at a state's first reading that shows it, and again for each new visit; gone is said once
/// for each visit, and someone in the zone and left once in a state, gone and left only after the 10 second window.
/// </summary>
public class PresenceEdgesTests
{
    /// <summary>How far a clock is set back, in seconds.</summary>
    private const double AnHour = 3600;

    /// <summary>When the first state in each test began.</summary>
    private static readonly DateTimeOffset Start = new(2026, 12, 7, 21, 0, 0, TimeSpan.Zero);

    private static readonly StateTicket First = new(2, OperatingState.Watching, Start, CancellationToken.None);

    /// <summary>The radar, as the register holds it down.</summary>
    private static readonly PartHealth RadarDown =
        new(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse);

    /// <summary>The heat sensor, as the register holds it down.</summary>
    private static readonly PartHealth HeatDown =
        new(DevicePart.HeatSensor, PartCondition.Unavailable, PartReason.BadReadings);

    private PresenceEdges _edges = null!;

    /// <summary>Fresh edges for each test, on the controller's default numbers.</summary>
    [SetUp]
    public void SetUp() => _edges = new PresenceEdges(new ControllerOptions());

    /// <summary>Someone sensed is said at the first reading, and not again while they are still there.</summary>
    [Test]
    public void SomeoneSensed_IsSaidOnce_WhileTheyStay()
    {
        var first = _edges.Observe(First, At(0.5), Radar(4));
        var again = _edges.Observe(First, At(1), Radar(4));

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(new[] { Sensed }));
            Assert.That(again, Is.Empty);
        });
    }

    /// <summary>Someone still there when a new state starts is said again, at that state's first reading.</summary>
    [Test]
    public void SomeoneStillThere_IsSaidAgain_InANewState()
    {
        _edges.Observe(First, At(0.5), Radar(4));
        var next = new StateTicket(3, OperatingState.Detection, At(1), CancellationToken.None);

        var inTheNext = _edges.Observe(next, At(1.5), Radar(4));

        Assert.That(inTheNext, Is.EqualTo(new[] { Sensed }));
    }

    /// <summary>
    /// The radar within 3 metres, the edge too, is someone in the zone; past it, only someone sensed.
    /// </summary>
    [TestCase(2.0, true)]
    [TestCase(3.0, true)]
    [TestCase(3.5, false)]
    public void TheRadarWithinThreeMetres_IsSomeoneInTheZone(double metres, bool inZone)
    {
        var said = _edges.Observe(First, At(0.5), Radar(metres));

        Assert.That(said, Is.EqualTo(inZone ? new[] { Sensed, InZone } : new[] { Sensed }));
    }

    /// <summary>
    /// The radar sensing someone with no distance is someone sensed, but says nothing of the zone: never in it, since
    /// nobody measured how far, and never out of it, so someone in the zone is never said to have left.
    /// </summary>
    [Test]
    public void TheRadarWithNoDistance_IsSomeoneSensed_AndSaysNothingOfTheZone()
    {
        _edges.Observe(First, At(0.5), Radar(2));
        var unmeasured = Readings(First, 1, 20, Radar(null));

        var nextState = new StateTicket(3, OperatingState.Detection, At(21), CancellationToken.None);
        var inANewState = _edges.Observe(nextState, At(21.5), Radar(null));

        Assert.Multiple(() =>
        {
            Assert.That(unmeasured, Is.Empty);
            Assert.That(inANewState, Is.EqualTo(new[] { Sensed }));
        });
    }

    /// <summary>Warmth alone is someone sensed, but never someone in the zone, since only the radar measures.</summary>
    [Test]
    public void WarmthAlone_IsSomeoneSensed_NeverInTheZone() =>
        Assert.That(_edges.Observe(First, At(0.5), Warmth()), Is.EqualTo(new[] { Sensed }));

    /// <summary>
    /// Gone is said once the window has passed since the last sighting, not a moment before, and only once.
    /// </summary>
    [Test]
    public void Gone_IsSaidOnce_TheWindowAfterTheLastSighting()
    {
        _edges.Observe(First, At(1), Radar(2));

        var early = Readings(First, 1.5, 10.5, Nobody());
        var onTime = _edges.Observe(First, At(11), Nobody());
        var later = Readings(First, 11.5, 20, Nobody());

        Assert.Multiple(() =>
        {
            Assert.That(early, Is.Empty);
            Assert.That(onTime, Is.EqualTo(new[] { Gone, Left }));
            Assert.That(later, Is.Empty);
        });
    }

    /// <summary>
    /// With nobody seen in a state, the window counts from when the state began, not from its first reading.
    /// </summary>
    [Test]
    public void WithNobodySeen_TheWindowCountsFromTheStatesStart()
    {
        var early = Readings(First, 0.5, 9.5, Nobody());
        var onTime = _edges.Observe(First, At(10), Nobody());

        Assert.Multiple(() =>
        {
            Assert.That(early, Is.Empty);
            Assert.That(onTime, Is.EqualTo(new[] { Gone, Left }));
        });
    }

    /// <summary>A sighting inside the window starts it again.</summary>
    [Test]
    public void ASightingInsideTheWindow_StartsItAgain()
    {
        _edges.Observe(First, At(1), Radar(4));
        Readings(First, 1.5, 7.5, Nobody());
        _edges.Observe(First, At(8), Warmth());

        var notYet = Readings(First, 8.5, 17.5, Nobody());
        var onTime = _edges.Observe(First, At(18), Nobody());

        Assert.Multiple(() =>
        {
            Assert.That(notYet, Is.EqualTo(new[] { Left }));
            Assert.That(onTime, Is.EqualTo(new[] { Gone }));
        });
    }

    /// <summary>
    /// A visitor who steps back past 3 metres has left once the window passes with no reading inside it, and a single
    /// reading past it changes nothing before then; they are still sensed, so not gone.
    /// </summary>
    [Test]
    public void AVisitorWhoStepsBack_HasLeft_OnlyAfterTheWindow()
    {
        _edges.Observe(First, At(1), Radar(2));

        var oneReadingPast = _edges.Observe(First, At(1.5), Radar(4));
        var notYet = Readings(First, 2, 10.5, Radar(4));
        var onTime = _edges.Observe(First, At(11), Radar(4));

        Assert.Multiple(() =>
        {
            Assert.That(oneReadingPast, Is.Empty);
            Assert.That(notYet, Is.Empty);
            Assert.That(onTime, Is.EqualTo(new[] { Left }));
        });
    }

    /// <summary>
    /// With no half that counts, nothing is said: no one sensed, and no one gone, however long it lasts, for unknown
    /// is not absence.
    /// </summary>
    [Test]
    public void WithNoHalfThatCounts_NothingIsSaid_HoweverLong()
    {
        _edges.Observe(First, At(0.5), Radar(2));

        var said = Enumerable.Range(2, 60)
            .SelectMany(second => _edges.Observe(First, At(second), NothingCounts()))
            .ToList();

        Assert.That(said, Is.Empty);
    }

    /// <summary>
    /// A stretch when nothing counted starts the window again: once a half counts once more and says nobody, gone and
    /// left come only a whole window later.
    /// </summary>
    [Test]
    public void AStretchWithNothingCounting_StartsTheWindowAgain()
    {
        _edges.Observe(First, At(0.5), Radar(2));
        _edges.Observe(First, At(15), NothingCounts());

        var soon = Readings(First, 15.5, 24.5, Nobody());
        var aWindowLater = _edges.Observe(First, At(25), Nobody());

        Assert.Multiple(() =>
        {
            Assert.That(soon, Is.Empty);
            Assert.That(aWindowLater, Is.EqualTo(new[] { Gone, Left }));
        });
    }

    /// <summary>
    /// A reading of nobody that comes after a gap no reading covered, as a read that hung would, is no evidence of
    /// absence: the window starts again there, and gone and left come only a whole window of readings later.
    /// </summary>
    [Test]
    public void NobodyAfterAGap_NeverEndsAVisit_UntilAWholeWindowOfReadings()
    {
        _edges.Observe(First, At(1), Radar(2));

        var afterAStall = _edges.Observe(First, At(15.5), Nobody());
        var notYet = Readings(First, 16, 25, Nobody());
        var aWindowLater = _edges.Observe(First, At(25.5), Nobody());

        Assert.Multiple(() =>
        {
            Assert.That(afterAStall, Is.Empty);
            Assert.That(notYet, Is.Empty);
            Assert.That(aWindowLater, Is.EqualTo(new[] { Gone, Left }));
        });
    }

    /// <summary>
    /// A sighting after a gap no reading covered still counts at once: a late reading of someone is someone.
    /// </summary>
    [Test]
    public void ASightingAfterAGap_StillCounts()
    {
        Readings(First, 0.5, 2, Nobody());

        var afterAStall = _edges.Observe(First, At(15), Radar(2));

        Assert.That(afterAStall, Is.EqualTo(new[] { Sensed, InZone }));
    }

    /// <summary>
    /// With the radar down, the heat sensor feeling someone says someone is there, and nothing of the zone; feeling
    /// nobody for a minute, it says nobody is gone or has left, for it feels only movement. Once the radar counts
    /// again and sees nobody, gone and left come a whole window later.
    /// </summary>
    [Test]
    public void TheHeatSensorAlone_SaysSomeone_ButNeverGoneOrLeft()
    {
        _edges.Observe(First, At(0.5), Radar(2));
        var nextState = new StateTicket(3, OperatingState.Detection, At(22), CancellationToken.None);
        var felt = Enumerable.Range(2, 20)
            .SelectMany(second => _edges.Observe(First, At(second), HeatAlone(true)))
            .ToList();

        var warmInANewState = _edges.Observe(nextState, At(23), HeatAlone(true));
        var coldForAMinute = Enumerable.Range(24, 60)
            .SelectMany(second => _edges.Observe(nextState, At(second), HeatAlone(false)))
            .ToList();
        var radarBackSoon = Readings(nextState, 84, 92.5, Nobody());
        var aWindowLater = _edges.Observe(nextState, At(93), Nobody());

        Assert.Multiple(() =>
        {
            Assert.That(felt, Is.Empty);
            Assert.That(warmInANewState, Is.EqualTo(new[] { Sensed }));
            Assert.That(coldForAMinute, Is.Empty);
            Assert.That(radarBackSoon, Is.Empty);
            Assert.That(aWindowLater, Is.EqualTo(new[] { Gone, Left }));
        });
    }

    /// <summary>Two movements three minutes apart in one state are two visits, each said as someone sensed.</summary>
    [Test]
    public void TwoMovementsThreeMinutesApart_AreSaidTwice()
    {
        var first = _edges.Observe(First, At(0.5), Radar(4));
        var quiet = Readings(First, 1, 180, Nobody());
        var second = _edges.Observe(First, At(180.5), Radar(4));

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(new[] { Sensed }));
            Assert.That(quiet, Has.No.Member(Sensed));
            Assert.That(second, Is.EqualTo(new[] { Sensed }));
        });
    }

    /// <summary>
    /// With the radar out, when nobody can be said to be gone, someone sensed is said again two minutes after they were
    /// last said, to the very reading, and not at the reading before.
    /// </summary>
    [TestCase(119.5, false)]
    [TestCase(120, true)]
    public void WithTheRadarOut_SomeoneIsSaidAgain_TwoMinutesAfterTheyWereLastSaid(double age, bool saidAgain)
    {
        _edges.Observe(First, At(0.5), HeatAlone(true));
        Readings(First, 1, age, HeatAlone(false));

        var next = _edges.Observe(First, At(0.5 + age), HeatAlone(true));

        Assert.That(next, Is.EqualTo(saidAgain ? new[] { Sensed } : []));
    }

    /// <summary>Two movements a minute apart are two visits, since the first was said to be gone.</summary>
    [Test]
    public void TwoMovementsAMinuteApart_AreSaidTwice()
    {
        var first = _edges.Observe(First, At(0.5), Radar(4));
        Readings(First, 1, 60, Nobody());
        var second = _edges.Observe(First, At(60.5), Radar(4));

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(new[] { Sensed }));
            Assert.That(second, Is.EqualTo(new[] { Sensed }));
        });
    }

    /// <summary>
    /// With one sensor broken, two sightings of the other three minutes apart are said twice, though a quiet motion
    /// sensor alone can't say that anyone left.
    /// </summary>
    [TestCase(true, TestName = "WithOneSensorBroken_TheOther_IsSaidTwice(the radar broken)")]
    [TestCase(false, TestName = "WithOneSensorBroken_TheOther_IsSaidTwice(the motion sensor broken)")]
    public void WithOneSensorBroken_TheOther_IsSaidTwice(bool radarBroken)
    {
        var someone = radarBroken ? HeatAlone(true) : RadarAlone(true);
        var nobody = radarBroken ? HeatAlone(false) : RadarAlone(false);

        var first = _edges.Observe(First, At(0.5), someone);
        Readings(First, 1, 180, nobody);
        var second = _edges.Observe(First, At(180.5), someone);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(new[] { Sensed }));
            Assert.That(second, Is.EqualTo(new[] { Sensed }));
        });
    }

    /// <summary>Someone the radar sees for a whole hour is one visit, said once.</summary>
    [Test]
    public void SomeoneThereForAnHour_IsSaidOnce()
    {
        var said = Readings(First, 0.5, 3600, Radar(4));

        Assert.That(said.Count(change => change == Sensed), Is.EqualTo(1));
    }

    /// <summary>
    /// Someone sensed and gone are said again for a second visit: in the zone and left are each said once, however many
    /// visits a state sees.
    /// </summary>
    [Test]
    public void ASecondVisit_SaysSensedAndGoneAgain_AndNothingOfTheZone()
    {
        var firstVisit = _edges.Observe(First, At(0.5), Radar(2));
        var firstQuiet = Readings(First, 1, 180, Nobody());
        var secondVisit = _edges.Observe(First, At(180.5), Radar(2));
        var secondQuiet = Readings(First, 181, 360, Nobody());

        Assert.Multiple(() =>
        {
            Assert.That(firstVisit, Is.EqualTo(new[] { Sensed, InZone }));
            Assert.That(firstQuiet, Is.EqualTo(new[] { Gone, Left }));
            Assert.That(secondVisit, Is.EqualTo(new[] { Sensed }));
            Assert.That(secondQuiet, Is.EqualTo(new[] { Gone }));
        });
    }

    /// <summary>
    /// Three minutes in which nothing could be read, or no reading came at all, end no visit, but someone sensed after
    /// them is said again: unknown is not absence, and it never hides somebody either.
    /// </summary>
    [TestCase(true, TestName = "AfterThreeUnreadableMinutes_SomeoneIsSaidAgain(readings where nothing counts)")]
    [TestCase(false, TestName = "AfterThreeUnreadableMinutes_SomeoneIsSaidAgain(no reading at all)")]
    public void AfterThreeUnreadableMinutes_SomeoneIsSaidAgain(bool readingsCame)
    {
        _edges.Observe(First, At(0.5), Radar(4));

        var unreadable = readingsCame ? Readings(First, 1, 180, NothingCounts()) : [];
        var next = _edges.Observe(First, At(180.5), Radar(4));

        Assert.Multiple(() =>
        {
            Assert.That(unreadable, Is.Empty);
            Assert.That(next, Is.EqualTo(new[] { Sensed }));
        });
    }

    /// <summary>A minute nobody could read, with someone before and after it, is still one visit.</summary>
    [Test]
    public void AfterOneUnreadableMinute_SomeoneIsNotSaidAgain()
    {
        _edges.Observe(First, At(0.5), Radar(4));
        Readings(First, 1, 60, NothingCounts());

        var next = _edges.Observe(First, At(60.5), Radar(4));

        Assert.That(next, Is.Empty);
    }

    /// <summary>
    /// Someone every three minutes is said each time, though one reading fails in every minute between: a failed
    /// reading doesn't start the two minutes again.
    /// </summary>
    [Test]
    public void AFailedReadingInEveryMinute_HidesNobody()
    {
        const double betweenVisits = 180;
        double[] visits = [0.5, 180.5, 360.5, 540.5, 720.5];
        var said = new List<PresenceChange>();

        foreach (var visit in visits)
        {
            said.AddRange(_edges.Observe(First, At(visit), Radar(4)));
            for (var later = 0.5; later < betweenVisits; later += 0.5)
            {
                var reading = later % 60 == 30 ? NothingCounts() : Nobody();
                said.AddRange(_edges.Observe(First, At(visit + later), reading));
            }
        }

        Assert.That(said.Count(change => change == Sensed), Is.EqualTo(visits.Length));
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
    /// A clock set back in the quiet after a visit starts the window again, so gone and left come a whole window after
    /// the first reading that follows it.
    /// </summary>
    [Test]
    public void AClockSetBackAfterAVisit_StartsTheWindowAgain()
    {
        _edges.Observe(First, At(1), Radar(2));
        Readings(First, 1.5, 5, Nobody());

        var early = Readings(First, 5.5 - AnHour, 15 - AnHour, Nobody());
        var onTime = _edges.Observe(First, At(15.5 - AnHour), Nobody());

        Assert.Multiple(() =>
        {
            Assert.That(early, Is.Empty);
            Assert.That(onTime, Is.EqualTo(new[] { Gone, Left }));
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

    /// <summary>The time this many seconds after the first state began.</summary>
    private static DateTimeOffset At(double seconds) => Start.AddSeconds(seconds);

    /// <summary>
    /// The same reading every half second, the sampler's pace, from one time to another, both included, and every
    /// change they make, in order.
    /// </summary>
    private List<PresenceChange> Readings(StateTicket ticket, double from, double to, PresenceReply reading)
    {
        var said = new List<PresenceChange>();
        for (var seconds = from; seconds <= to; seconds += 0.5)
            said.AddRange(_edges.Observe(ticket, At(seconds), reading));
        return said;
    }

    /// <summary>The radar sees someone this far away, or at no distance measured, and nothing warm, both ok.</summary>
    private static PresenceReply Radar(double? metres) =>
        new(new RadarReading(true, metres), new HeatReading(false), [], [], []);

    /// <summary>The heat sensor feels someone, and the radar sees nothing, both ok.</summary>
    private static PresenceReply Warmth() => new(new RadarReading(false, 0), new HeatReading(true), [], [], []);

    /// <summary>Neither sensor senses anyone, both ok.</summary>
    private static PresenceReply Nobody() => new(new RadarReading(false, 0), new HeatReading(false), [], [], []);

    /// <summary>The radar is left out, down, and the heat sensor feels someone or not.</summary>
    private static PresenceReply HeatAlone(bool warm) => new(null, new HeatReading(warm), [RadarDown], [], []);

    /// <summary>The heat sensor is left out, down, and the radar sees someone four metres away or nobody.</summary>
    private static PresenceReply RadarAlone(bool seen) =>
        new(new RadarReading(seen, seen ? 4 : 0), null, [HeatDown], [], []);

    /// <summary>Both halves are left out, down: nothing that counts was read.</summary>
    private static PresenceReply NothingCounts() => new(null, null, [RadarDown, HeatDown], [], []);
}
