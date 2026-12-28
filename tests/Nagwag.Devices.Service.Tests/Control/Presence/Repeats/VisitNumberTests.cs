using LouisAgent.Choices;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using static Nagwag.Devices.Service.Control.Presence.PresenceChange;
using static Nagwag.Devices.Service.Tests.Control.Presence.PresenceEdgesTests;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Repeats;

/// <summary>The number each sighting's visit gets: up with somebody new, and never with a change of state.</summary>
public sealed class VisitNumberTests
{
    private PresenceEdges _edges = null!;

    /// <summary>Fresh edges for each test, on the controller's default numbers.</summary>
    [SetUp]
    public void SetUp() => _edges = new PresenceEdges(new ControllerOptions());

    /// <summary>Somebody who stays in view while the camera goes from state to state is one visit.</summary>
    [Test]
    public void SomebodyInViewThroughThreeStates_IsOneVisit()
    {
        var visits = new List<long>();
        for (var seconds = 0.5; seconds <= 9; seconds += 0.5)
        {
            var ticket = seconds switch
            {
                <= 3 => First,
                <= 6 => NewState(3, OperatingState.Detection, 3),
                _ => NewState(4, OperatingState.Verification, 6)
            };
            visits.Add(VisitAt(ticket, seconds, Radar(4)));
        }

        Assert.That(visits.Distinct(), Is.EqualTo(new long[] { 1 }));
    }

    /// <summary>
    /// With the radar out, two movements three minutes apart are two visits, in one state or with a new state begun
    /// between them.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public void WithTheRadarOut_ThreeMinutesApart_AreTwoVisits(bool isInANewState)
    {
        var first = VisitAt(First, 0.5, Motion(felt: true));
        Readings(_edges, First, 1, 60, Motion(felt: false));

        var later = isInANewState ? NewState(3, OperatingState.Detection, 60) : First;
        Readings(_edges, later, 60.5, 180, Motion(felt: false));
        var second = VisitAt(later, 180.5, Motion(felt: true));

        Assert.That(new[] { first, second }, Is.EqualTo(new long[] { 1, 2 }));
    }

    /// <summary>
    /// Once somebody was said to be gone, whoever comes is a new visit, though a new state began meanwhile: at that
    /// state's first reading, or some seconds into it.
    /// </summary>
    [TestCase(12.5)]
    [TestCase(17)]
    public void OnceGoneWasSaid_ANewStateDoesNotHideTheNextVisit(double back)
    {
        var first = VisitAt(First, 0.5, Radar(4));
        var quiet = Readings(_edges, First, 1, 12, Nobody());

        var next = NewState(3, OperatingState.Verification, 12);
        Readings(_edges, next, 12.5, back - 0.5, Nobody());
        var second = VisitAt(next, back, Radar(4));

        Assert.Multiple(() =>
        {
            Assert.That(quiet, Has.Member(Gone));
            Assert.That(new[] { first, second }, Is.EqualTo(new long[] { 1, 2 }));
        });
    }

    /// <summary>
    /// With the radar out, two movements a minute apart are one visit, and nobody is said to be gone between them: a
    /// quiet motion sensor ends nothing.
    /// </summary>
    [Test]
    public void WithTheRadarOut_AMinuteApart_IsOneVisit_AndNobodyIsGone()
    {
        var first = VisitAt(First, 0.5, Motion(felt: true));
        var quiet = Readings(_edges, First, 1, 60, Motion(felt: false));
        var second = VisitAt(First, 60.5, Motion(felt: true));

        Assert.Multiple(() =>
        {
            Assert.That(quiet, Is.Empty);
            Assert.That(new[] { first, second }, Is.EqualTo(new long[] { 1, 1 }));
        });
    }

    /// <summary>
    /// With the radar out, people nine seconds apart share one visit for as long as they keep coming, five minutes
    /// here. Ten seconds apart, the two minutes end a visit twice in that time.
    /// </summary>
    [TestCase(9, 1)]
    [TestCase(10, 3)]
    public void WithTheRadarOut_FiveMinutesOfPeopleThisFarApart_AreThisManyVisits(int secondsApart, int visits)
    {
        var numbers = new List<long>();
        for (var seconds = 0; seconds <= 300; seconds++)
        {
            var isMovement = seconds % secondsApart == 0;
            var number = VisitAt(First, seconds + 0.5, Motion(isMovement));
            if (isMovement)
                numbers.Add(number);
        }

        Assert.That(numbers.Distinct(), Is.EqualTo(Enumerable.Range(1, visits)));
    }

    /// <summary>
    /// With the radar out and the clock set back an hour between two movements a minute apart, the second is a new
    /// visit, since nothing tells how long ago the first was.
    /// </summary>
    [Test]
    public void WithTheRadarOut_AClockSetBackBetweenTwoMovements_MakesTheSecondANewVisit()
    {
        const double anHour = 3600;
        var first = VisitAt(First, 0.5, Motion(felt: true));
        Readings(_edges, First, 1, 30, Motion(felt: false));

        Readings(_edges, First, 30.5 - anHour, 60 - anHour, Motion(felt: false));
        var second = VisitAt(First, 60.5 - anHour, Motion(felt: true));

        Assert.That(new[] { first, second }, Is.EqualTo(new long[] { 1, 2 }));
    }

    /// <summary>
    /// What the sampler queues for somebody sensed carries the number that very reading gave the visit.
    /// </summary>
    [Test]
    public async Task EachQueuedSighting_CarriesItsOwnReadingsNumber()
    {
        await using var rig = new ControllerRig();
        await rig.Register.RefreshAsync(CancellationToken.None);
        using var stopping = new CancellationTokenSource();
        var queue = new ControlQueue();
        var sampling = SamplerInto(queue, rig).RunAsync(stopping.Token);

        // The rig's controller never starts, so this sampler alone reads the sensors, and nothing else reads its queue.
        await rig.ReadOnceAsync(ControllerRig.Radar(4));
        await rig.ReadForAsync(ControllerRig.Nobody(), TimeSpan.FromSeconds(15));
        await rig.ReadOnceAsync(ControllerRig.Radar(4));
        await ControllerRig.UntilAsync(() => LinesOfSensed(rig) == 2, "The second visit's line");
        await stopping.CancelAsync();
        await sampling.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        Assert.That(await SensedVisitsAsync(queue, 2), Is.EqualTo(new long[] { 1, 2 }));
    }

    /// <summary>
    /// With the radar out, somebody wakes the camera at ten seconds and is said again in Detection at two minutes,
    /// which writes nothing down. So whoever comes 125 seconds after the wake is a new visit.
    /// </summary>
    [Test]
    public void WithTheRadarOut_ARepeatThatIsNotWrittenDown_DoesNotPutTheNextVisitOff()
    {
        var woken = VisitAt(First, 10, Motion(felt: true));
        var busy = NewState(3, OperatingState.Detection, 10);
        Readings(_edges, busy, 10.5, 119.5, Motion(felt: false));
        var again = VisitAt(busy, 120, Motion(felt: true));
        Readings(_edges, busy, 120.5, 134.5, Motion(felt: false));
        var next = VisitAt(busy, 135, Motion(felt: true));

        Assert.That(new[] { woken, again, next }, Is.EqualTo(new long[] { 1, 1, 2 }));
    }

    /// <summary>
    /// With the radar out, somebody wakes the camera, and movements follow 110, 125 and 231 seconds later. Whoever
    /// comes less than two minutes after the last one written down shares their event, so it can be somebody else than
    /// before who shares one.
    /// </summary>
    [Test]
    public void WithTheRadarOut_WhoeverComesWithinTwoMinutesOfTheLastWrittenDown_SharesTheirVisit()
    {
        var busy = NewState(3, OperatingState.Detection, 0);
        var visits = new List<long> { VisitAt(First, 0, Motion(felt: true)) };
        for (var seconds = 0.5; seconds <= 231; seconds += 0.5)
        {
            var isMovement = seconds is 110 or 125 or 231;
            var visit = VisitAt(busy, seconds, Motion(isMovement));
            if (isMovement)
                visits.Add(visit);
        }

        Assert.That(visits, Is.EqualTo(new long[] { 1, 1, 2, 2 }));
    }

    /// <summary>
    /// With the radar out, somebody who woke the camera is written down once more in Fault, a minute later, and the two
    /// minutes count from there: the movement at 130 seconds is still the same visit, and the one at 181 is new.
    /// </summary>
    [Test]
    public void WithTheRadarOut_ARepeatWrittenDownInFault_StartsTheTwoMinutesAgain()
    {
        var fault = NewState(3, OperatingState.Fault, 50);
        var visits = new List<long> { VisitAt(First, 0.5, Motion(felt: true)) };
        Readings(_edges, First, 1, 50, Motion(felt: false));
        for (var seconds = 50.5; seconds <= 181; seconds += 0.5)
        {
            var isMovement = seconds is 60.5 or 130 or 181;
            var visit = VisitAt(fault, seconds, Motion(isMovement));
            if (isMovement)
                visits.Add(visit);
        }

        Assert.That(visits, Is.EqualTo(new long[] { 1, 1, 1, 2 }));
    }

    /// <summary>
    /// With the radar out and a movement every minute, a new state fifty seconds after the first says the next one
    /// again, and the two minutes still count from the first, which was written down: the movement at two minutes is
    /// new.
    /// </summary>
    [Test]
    public void WithTheRadarOut_TheTwoMinutesCountFromWhenSomebodyWasLastWrittenDown()
    {
        var next = NewState(3, OperatingState.Detection, 50);
        var visits = new List<long>();
        for (var seconds = 0.5; seconds <= 180.5; seconds += 0.5)
        {
            var isMovement = seconds % 60 == 0.5;
            var visit = VisitAt(seconds <= 50 ? First : next, seconds, Motion(isMovement));
            if (isMovement)
                visits.Add(visit);
        }

        Assert.That(visits, Is.EqualTo(new long[] { 1, 1, 2, 2 }));
    }

    /// <summary>
    /// With the radar out and a movement every minute, somebody written down in Boot starts the two minutes there, and
    /// the same visit heard again in Boot doesn't. The first movement in the Watching after it is a new visit, which
    /// starts them afresh.
    /// </summary>
    [Test]
    public void WithTheRadarOut_AVisitWrittenDownInBoot_StartsTheTwoMinutesThere()
    {
        var boot = NewState(3, OperatingState.Boot, 0);
        var watching = NewState(4, OperatingState.Watching, 130) with { Look = First.Look + 1 };
        var visits = new List<long>();
        for (var seconds = 0.5; seconds <= 300.5; seconds += 0.5)
        {
            var isMovement = seconds % 60 == 0.5;
            var visit = VisitAt(seconds <= 130 ? boot : watching, seconds, Motion(isMovement));
            if (isMovement)
                visits.Add(visit);
        }

        Assert.That(visits, Is.EqualTo(new long[] { 1, 1, 2, 3, 3, 4 }));
    }

    /// <summary>
    /// A new state six seconds into a quiet doesn't start the quiet again, so somebody who comes after more than ten
    /// quiet seconds is a new visit.
    /// </summary>
    [Test]
    public void AQuietThatGoesOnThroughANewState_EndsTheVisit()
    {
        var first = VisitAt(First, 0.5, Radar(4));
        Readings(_edges, First, 1, 6, Nobody());

        var next = NewState(3, OperatingState.Verification, 6);
        Readings(_edges, next, 6.5, 11.5, Nobody());
        var second = VisitAt(next, 12, Radar(4));

        Assert.That(new[] { first, second }, Is.EqualTo(new long[] { 1, 2 }));
    }

    /// <summary>
    /// The same quiet with no reading from three seconds to eight isn't ten quiet seconds, so somebody who comes after
    /// it is still the same visit: a stretch nobody read is no quiet.
    /// </summary>
    [Test]
    public void AHoleInTheReadings_IsNotQuiet()
    {
        var first = VisitAt(First, 0.5, Radar(4));
        Readings(_edges, First, 1, 3, Nobody());

        var next = NewState(3, OperatingState.Verification, 6);
        Readings(_edges, next, 8, 11.5, Nobody());
        var second = VisitAt(next, 12, Radar(4));

        Assert.That(new[] { first, second }, Is.EqualTo(new long[] { 1, 1 }));
    }

    /// <summary>
    /// A state that begins near the end of a hole says gone just before the visit's own quiet is ten seconds long, and
    /// that ends the visit too: somebody who comes at the very next reading is new.
    /// </summary>
    [Test]
    public void GoneSaidSoonAfterAHole_EndsTheVisit()
    {
        var first = VisitAt(First, 0.5, Radar(4));
        Readings(_edges, First, 1, 3, Nobody());

        var next = NewState(3, OperatingState.Verification, 7.4);
        var before = Readings(_edges, next, 8, 17, Nobody());
        var atTheLast = _edges.Observe(next, At(17.5), Nobody());
        var second = VisitAt(next, 18, Radar(4));

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.Empty);
            Assert.That(atTheLast, Has.Member(Gone));
            Assert.That(new[] { first, second }, Is.EqualTo(new long[] { 1, 2 }));
        });
    }

    /// <summary>The number of the visit after this reading.</summary>
    private long VisitAt(StateTicket ticket, double seconds, PresenceReply reading)
    {
        _edges.Observe(ticket, At(seconds), reading);
        return _edges.Visit;
    }

    /// <summary>A later state, begun this many seconds after the first.</summary>
    private static StateTicket NewState(long generation, OperatingState state, double since) =>
        new(generation, state, At(since), CancellationToken.None, First.Look);

    /// <summary>The radar is left out, and the motion sensor feels someone or not.</summary>
    private static PresenceReply Motion(bool felt) => new(null, new HeatReading(felt), [], [], []);

    /// <summary>A sampler of its own over the rig's sensors, clock and log, which writes into this queue.</summary>
    private static PresenceSampler SamplerInto(ControlQueue queue, ControllerRig rig)
    {
        var calls = new PartCalls(rig.Register, rig.Overdue, camera: null);
        var options = Options.Create(new ControllerOptions());
        var presenceOptions = Options.Create(new PresenceOptions());
        return new PresenceSampler(rig.Presence, new PresenceEvidence(rig.Register), calls, OpenPace.CreateSigns(),
            rig.Register, rig.States, queue, options, presenceOptions, rig.SamplerClock, rig.SamplerLogger);
    }

    /// <summary>How many times the log says that somebody was sensed.</summary>
    private static int LinesOfSensed(ControllerRig rig) =>
        rig.SamplerLogger.Lines.Count(line => line.Text.Contains(Sensed.Wire()));

    /// <summary>The visits of the first sightings of somebody sensed in this queue, this many of them.</summary>
    private static async Task<List<long>> SensedVisitsAsync(ControlQueue queue, int count)
    {
        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var visits = new List<long>();
        await foreach (var input in queue.ReadAllAsync(patience.Token))
        {
            if (input is ControlInput.Sensed { Change: Sensed } sensed)
                visits.Add(sensed.Sighting.Visit);
            if (visits.Count == count)
                break;
        }

        return visits;
    }
}
