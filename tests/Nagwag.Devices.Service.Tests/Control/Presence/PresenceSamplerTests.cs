using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes.Presence;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Tests.Control.Events.InFault;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence;

/// <summary>
/// The sampler keeps only the halves of presence trusted from before the read to after it. A half that is down is no
/// evidence either way: what it still says can't wake the camera or keep a visit going, while the other half,
/// healthy, still can. The heat sensor alone never ends a visit, and presence never finishes an event or ends the
/// alert. Each change it hears is one line on the log, naming the change, the state and what each half said.
/// </summary>
public class PresenceSamplerTests
{
    /// <summary>Why the radar is down in these tests: it stopped answering.</summary>
    private const PartReason RadarDown = PartReason.NoResponse;

    private ControllerRig _rig = null!;

    /// <summary>A test's own controller, fresh each time.</summary>
    [SetUp]
    public void SetUp() => _rig = new ControllerRig();

    /// <summary>Stops the controller and lets its parts go.</summary>
    [TearDown]
    public async Task TearDown() => await _rig.DisposeAsync();

    /// <summary>
    /// A radar the register holds down, still saying someone is a metre away, wakes nothing: the camera keeps
    /// watching and opens no event.
    /// </summary>
    [Test]
    public async Task ARadarDown_SayingSomeoneIsClose_WakesNothing()
    {
        await _rig.StartWatchingAsync();
        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);

        _rig.Presence.Sense(Radar(1));
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(3));

        Assert.Multiple(() =>
        {
            Assert.That(_rig.States.Current, Is.EqualTo(Watching));
            Assert.That(_rig.Ledger.Driving, Is.Null);
        });
    }

    /// <summary>
    /// With the radar down, a warm body the heat sensor feels wakes the camera: a movement it feels is someone there.
    /// </summary>
    [Test]
    public async Task AWarmBodyFelt_WakesTheCamera_WhileTheRadarIsDown()
    {
        await _rig.StartWatchingAsync();
        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);

        var woken = await _rig.WakeAsync(Warmth());

        Assert.That(_rig.Ledger.Driving, Is.EqualTo(woken));
    }

    /// <summary>
    /// With the radar down, the heat sensor feeling nobody for a minute never ends the visit the radar began: it feels
    /// only movement, so someone standing still would feel like nobody.
    /// </summary>
    [Test]
    public async Task TheHeatSensorAlone_FeelingNobody_NeverEndsDetection()
    {
        await _rig.StartWatchingAsync();
        await _rig.SenseUntilAsync(Radar(4), Detection);

        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);
        _rig.Presence.Sense(Nobody());
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(60));

        Assert.That(_rig.States.Current, Is.EqualTo(Detection));
    }

    /// <summary>
    /// One reading that hangs longer than the window and then comes back with nobody never ends the visit: the time it
    /// hung read nothing. Readings on time after it end the visit a whole window later. The read's deadline is set
    /// longer than the stall, since a read past it is a sensor's fault, not a reading.
    /// </summary>
    [Test]
    public async Task AStalledReadOfNobody_NeverEndsAVisit_UntilAWholeWindowOfReadings()
    {
        await _rig.DisposeAsync();
        var pastTheStall = new PresenceOptions { ReadDeadline = TimeSpan.FromSeconds(30) };
        _rig = new ControllerRig(pastTheStall);
        await _rig.StartWatchingAsync();
        await _rig.SenseUntilAsync(Radar(4), Detection);
        var stalls = 0;

        // The next reading hangs fifteen seconds, longer than the window, and comes back with nobody there.
        _rig.Presence.Sense(Nobody());
        _rig.Presence.DuringRead(() =>
        {
            if (Interlocked.Increment(ref stalls) == 1)
                _rig.Clock.Advance(TimeSpan.FromSeconds(15));
        });
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(1));
        var afterTheStall = _rig.States.Current;
        var toEnd = await _rig.PassTimeUntilAsync(Recovery, TimeSpan.FromSeconds(12));

        Assert.Multiple(() =>
        {
            Assert.That(afterTheStall, Is.EqualTo(Detection));
            Assert.That(toEnd, Is.GreaterThanOrEqualTo(TimeSpan.FromSeconds(8.5)));
        });
    }

    /// <summary>With the radar down, the heat sensor feeling nobody for a minute never ends Tracking.</summary>
    [Test]
    public async Task TheHeatSensorAlone_FeelingNobody_NeverEndsTracking()
    {
        await ReachTrackingAsync();

        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);
        _rig.Presence.Sense(Nobody());
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(60));

        Assert.That(_rig.States.Current, Is.EqualTo(Tracking));
    }

    /// <summary>With the radar down, a warm body the heat sensor still feels keeps the visit: nobody is gone.</summary>
    [Test]
    public async Task AWarmBodyStillFelt_KeepsTheVisit_WhileTheRadarIsDown()
    {
        await _rig.StartWatchingAsync();
        await _rig.SenseUntilAsync(Radar(4), Detection);

        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);
        _rig.Presence.Sense(Warmth());
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(15));

        Assert.That(_rig.States.Current, Is.EqualTo(Detection));
    }

    /// <summary>
    /// With the radar down, the heat sensor feeling nobody for a minute never lets the visitor leave the zone: only
    /// the radar knows how far someone is, and a still visitor feels like nobody.
    /// </summary>
    [Test]
    public async Task TheHeatSensorAlone_FeelingNobody_NeverEndsInteraction()
    {
        await ReachInteractionAsync();

        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);
        _rig.Presence.Sense(Nobody());
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(60));

        Assert.That(_rig.States.Current, Is.EqualTo(Interaction));
    }

    /// <summary>
    /// With the radar down, a warm body the heat sensor still feels keeps Interaction: warmth says nothing of the
    /// zone, so nobody has left it.
    /// </summary>
    [Test]
    public async Task AWarmBodyStillFelt_KeepsInteraction_WhileTheRadarIsDown()
    {
        await ReachInteractionAsync();

        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);
        _rig.Presence.Sense(Warmth());
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(15));

        Assert.That(_rig.States.Current, Is.EqualTo(Interaction));
    }

    /// <summary>Once the radar answers ok again, its word counts: someone it sees wakes the camera.</summary>
    [Test]
    public async Task ARadarBackOk_CountsAgain()
    {
        await _rig.StartWatchingAsync();
        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);
        _rig.Presence.Sense(Radar(4));
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(2));
        var whileDown = _rig.States.Current;

        await _rig.Register.RefreshAsync(CancellationToken.None);
        await _rig.PassTimeUntilAsync(Detection, TimeSpan.FromSeconds(3));

        Assert.That(whileDown, Is.EqualTo(Watching));
    }

    /// <summary>
    /// What presence says never finishes an event or ends the alert: in Alert, with the radar down and nobody felt for
    /// longer than the window, the alert keeps its danger and the event stays unfinished, until the board says.
    /// </summary>
    [Test]
    public async Task Presence_NeverFinishesAnEvent_NorEndsTheAlert()
    {
        await _rig.StartWatchingAsync();
        var visit = await _rig.WakeAsync(Radar(4));
        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.DangerConfirmed));
        await _rig.UntilAsync(Alert);

        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);
        _rig.Presence.Sense(Nobody());
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(15));

        Assert.Multiple(() =>
        {
            Assert.That(_rig.States.Current, Is.EqualTo(Alert));
            Assert.That(_rig.Ledger.Causes.Holds(visit), Is.True);
            Assert.That(_rig.Ledger.Find(visit)!.IsFinished, Is.False);
        });
    }

    /// <summary>A change travels on the log by its wire name.</summary>
    [TestCase(PresenceChange.Sensed, "sensed")]
    [TestCase(PresenceChange.Gone, "gone")]
    [TestCase(PresenceChange.InZone, "in_zone")]
    [TestCase(PresenceChange.Left, "left")]
    public void AChange_HasItsWireName(PresenceChange change, string name) =>
        Assert.That(change.Wire(), Is.EqualTo(name));

    /// <summary>What a half said travels on the log by its wire name.</summary>
    [TestCase(HalfEvidence.Seen, "seen")]
    [TestCase(HalfEvidence.NotSeen, "not_seen")]
    [TestCase(HalfEvidence.NotCounted, "not_counted")]
    public void AHalfsWord_HasItsWireName(HalfEvidence said, string name) =>
        Assert.That(said.Wire(), Is.EqualTo(name));

    /// <summary>A radar that detects is seen, one that doesn't is not seen, and one not kept is not counted.</summary>
    [TestCase(true, HalfEvidence.Seen)]
    [TestCase(false, HalfEvidence.NotSeen)]
    [TestCase(null, HalfEvidence.NotCounted)]
    public void TheRadarsHalf_SaysWhatItsReadingSaid(bool? detected, HalfEvidence said)
    {
        RadarReading? radar = detected is { } sensed ? new RadarReading(sensed, 2) : null;

        Assert.That(HalfEvidences.Of(radar), Is.EqualTo(said));
    }

    /// <summary>A heat sensor feeling someone is seen, feeling nobody not seen, and not kept not counted.</summary>
    [TestCase(true, HalfEvidence.Seen)]
    [TestCase(false, HalfEvidence.NotSeen)]
    [TestCase(null, HalfEvidence.NotCounted)]
    public void TheHeatSensorsHalf_SaysWhatItsReadingSaid(bool? detected, HalfEvidence said)
    {
        HeatReading? heat = detected is { } felt ? new HeatReading(felt) : null;

        Assert.That(HalfEvidences.Of(heat), Is.EqualTo(said));
    }

    /// <summary>
    /// Someone close, sensed in Watching, is two changes in one reading, sensed and in the zone, and each is one line
    /// naming Watching, the radar seen and the heat sensor not seen.
    /// </summary>
    [Test]
    public async Task ASighting_WritesOneLinePerChange_NamingTheStateAndBothHalves()
    {
        await _rig.StartWatchingAsync();
        var before = _rig.SamplerLogger.Lines.Count;

        await _rig.SenseUntilAsync(Radar(1), Detection);
        await UntilLinesAsync(before + 2);

        var written = _rig.SamplerLogger.Lines.Skip(before).Select(line => line.Text).Take(2);
        Assert.That(written,
            Is.EqualTo(new[]
            {
                ChangeLine("sensed", Watching, "seen", "not_seen"),
                ChangeLine("in_zone", Watching, "seen", "not_seen")
            }));
    }

    /// <summary>
    /// A reading belongs to the state it was asked for in: somebody read while the camera went from Watching to Alert
    /// is on the log as sensed in Watching, and opens no event in Alert.
    /// </summary>
    [Test]
    public async Task AReadingUnderWayAsTheStateChanges_BelongsToTheStateBefore()
    {
        await _rig.StartWatchingAsync();
        var before = _rig.SamplerLogger.Lines.Count;
        _rig.Presence.Sense(Radar(4));

        // One reading is held at the sensors, and the clock never moves again, so no other reading comes.
        _rig.Presence.Reads.Hold();
        var reached = _rig.Presence.Reads.Reached;
        await UntilTimersRanAsync(_rig.Clock);
        _rig.Clock.Advance(TimeSpan.FromMilliseconds(500));
        await UntilAsync(() => _rig.Presence.Reads.Reached > reached, "The reading");

        _rig.Flow.Send(new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Request));
        await _rig.UntilAsync(Alert);
        _rig.Presence.Reads.LetGo();
        await UntilLinesAsync(before + 1);
        await _rig.SettleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_rig.SamplerLogger.Lines.Skip(before).Select(line => line.Text),
                Is.EqualTo(new[] { ChangeLine("sensed", Watching, "seen", "not_seen") }));
            Assert.That(OpenedEvents.LinesIn(_rig.LedgerLogger), Is.Empty, "The events opened.");
            Assert.That(_rig.States.Current, Is.EqualTo(Alert));
        });
    }

    /// <summary>
    /// Someone sensed a few metres away is one line in Watching and one in Detection, which hears it again; readings
    /// that go on saying the same thing there write no more. A quiet case: it holds only while nothing is written.
    /// </summary>
    [Test]
    public async Task ReadingsThatChangeNothing_WriteNoLine()
    {
        await _rig.StartWatchingAsync();
        var before = _rig.SamplerLogger.Lines.Count;
        await _rig.SenseUntilAsync(Radar(4), Detection);
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(1));
        await UntilLinesAsync(before + 2);
        var settled = _rig.SamplerLogger.Lines.Count;

        await _rig.PassTimeAsync(TimeSpan.FromSeconds(5));

        Assert.That(_rig.SamplerLogger.Lines.Skip(settled), Is.Empty);
    }

    /// <summary>A half the register holds down is named as not counted on the line its other half wrote.</summary>
    [Test]
    public async Task AHalfDown_IsNamedNotCounted()
    {
        await _rig.StartWatchingAsync();
        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);
        var before = _rig.SamplerLogger.Lines.Count;

        await _rig.WakeAsync(Warmth());
        await UntilLinesAsync(before + 1);

        Assert.That(_rig.SamplerLogger.Lines.Skip(before).Select(line => line.Text).FirstOrDefault(),
            Is.EqualTo(ChangeLine("sensed", Watching, "not_counted", "seen")));
    }

    /// <summary>
    /// Waits, in real time and bounded, until the sampler has written this many lines: it queues a change before it
    /// writes the change's line, so the camera can turn before the line is there.
    /// </summary>
    private Task UntilLinesAsync(int count) =>
        UntilAsync(() => _rig.SamplerLogger.Lines.Count >= count, $"Line {count} of the sampler's log");

    /// <summary>The change line the log should hold for these words.</summary>
    private static string ChangeLine(string change, OperatingState state, string radar, string heatSensor)
    {
        var changed = new PresenceChangedHoles(change, state, radar, heatSensor);
        return MessageText.Format(ControllerMessage.PresenceChanged, changed);
    }

    /// <summary>A visit the board accepted and confirmed, its visitor still a few metres away.</summary>
    private async Task ReachTrackingAsync()
    {
        await _rig.StartWatchingAsync();
        var visit = await _rig.WakeAsync(Radar(4));

        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.Accepted));
        await _rig.UntilAsync(Verification);
        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.Confirmed));
        await _rig.UntilAsync(Tracking);
    }

    /// <summary>The same visit, its visitor now close enough to speak to.</summary>
    private async Task ReachInteractionAsync()
    {
        await ReachTrackingAsync();
        await _rig.SenseUntilAsync(Radar(2), Interaction);
    }

    /// <summary>The heat sensor feels a body's warmth, and the radar sees nothing.</summary>
    private static PresenceReading Warmth() => new(new RadarReading(false, 0), new HeatReading(true));
}
