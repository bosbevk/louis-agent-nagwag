using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Messages.Events;
using Nagwag.Devices.Service.Messages.Events.Holes;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Control.Events;

/// <summary>
/// The ledger's correlation table: what the camera does with each outcome and control the flow brings, row by row,
/// and the alert's causes, each ended only by what owns it.
/// </summary>
public class EventLedgerTests
{
    private LedgerDrive _drive = null!;

    /// <summary>A camera waiting in Watching.</summary>
    [SetUp]
    public void SetUp() => _drive = LedgerDrive.Watching();

    /// <summary>The state's lease goes with the test.</summary>
    [TearDown]
    public void TearDown() => _drive.Dispose();

    /// <summary>
    /// A wake opens an event in the camera's area, and it drives the camera before anything refers to it.
    /// </summary>
    [Test]
    public void AWake_OpensAnEvent_ThatDrivesTheCamera()
    {
        var woken = _drive.Wake();

        var record = _drive.Ledger.Find(woken);
        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Detection));
            Assert.That(_drive.Ledger.Driving, Is.EqualTo(woken));
            Assert.That(record?.Area, Is.EqualTo(LedgerDrive.Area));
            Assert.That(record?.Outcomes, Is.Empty);
        });
    }

    /// <summary>The driving event's outcomes take the camera on, and each is written on its record in order.</summary>
    [Test]
    public void TheDrivingEventsOutcomes_MoveTheCamera_AndAreWrittenInOrder()
    {
        var woken = _drive.Wake();

        _drive.Outcome(woken, OutcomeKind.Accepted);
        _drive.Outcome(woken, OutcomeKind.Confirmed);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Tracking));
            Assert.That(_drive.Ledger.Find(woken)?.Outcomes,
                Is.EqualTo(new[] { OutcomeKind.Accepted, OutcomeKind.Confirmed }));
        });
    }

    /// <summary>An outcome that came already is ignored, and written once.</summary>
    /// <summary>
    /// The ledger says whether the driving event was accepted: not while nobody drives, not before its acceptance, and
    /// once it came.
    /// </summary>
    [Test]
    public void TheLedger_SaysWhetherTheDrivingEventWasAccepted()
    {
        var beforeAWake = _drive.Ledger.DrivingAccepted;
        var woken = _drive.Wake();
        var beforeItsAcceptance = _drive.Ledger.DrivingAccepted;

        _drive.Outcome(woken, OutcomeKind.Accepted);

        Assert.Multiple(() =>
        {
            Assert.That(beforeAWake, Is.False);
            Assert.That(beforeItsAcceptance, Is.False);
            Assert.That(_drive.Ledger.DrivingAccepted, Is.True);
        });
    }

    /// <summary>An outcome heard twice for the same event is kept once.</summary>
    [Test]
    public void ADuplicate_IsIgnored()
    {
        var woken = _drive.Wake();
        _drive.Outcome(woken, OutcomeKind.Accepted);

        _drive.Outcome(woken, OutcomeKind.Accepted);

        Assert.That(_drive.Ledger.Find(woken)?.Outcomes, Is.EqualTo(new[] { OutcomeKind.Accepted }));
    }

    /// <summary>An outcome for an event already finished changes nothing.</summary>
    [Test]
    public void ALateOutcomeForAFinishedEvent_ChangesNothing()
    {
        var woken = _drive.Wake();
        _drive.Outcome(woken, OutcomeKind.Accepted);
        _drive.Outcome(woken, OutcomeKind.Finished);

        _drive.Outcome(woken, OutcomeKind.Confirmed);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Verification));
            Assert.That(_drive.Ledger.Find(woken)?.Outcomes,
                Is.EqualTo(new[] { OutcomeKind.Accepted, OutcomeKind.Finished }));
        });
    }

    /// <summary>
    /// An outcome for an event the camera never made is logged as a correlation problem, and changes nothing.
    /// </summary>
    [Test]
    public void AnUnknownEvent_IsLogged_AndChangesNothing()
    {
        _drive.Wake();
        var stranger = DeviceEventId.New();
        var unknown = new UnknownEventHoles(stranger.ToString());

        _drive.Outcome(stranger, OutcomeKind.Accepted);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Detection));
            Assert.That(_drive.Ledger.Find(stranger), Is.Null);
            Assert.That(_drive.Logger.Lines.Select(line => line.Text),
                Does.Contain(MessageText.Format(EventLedgerMessage.UnknownEvent, unknown)));
        });
    }

    /// <summary>
    /// An outcome naming another area than its event's is logged as a correlation problem, and changes nothing.
    /// </summary>
    [Test]
    public void AnOutcomeFromAnotherArea_IsLogged_AndChangesNothing()
    {
        var woken = _drive.Wake();
        var elsewhere = new OtherAreaHoles(woken.ToString(), "back-yard", LedgerDrive.Area);

        _drive.Read(new FlowInput.EventOutcome(woken, "back-yard", OutcomeKind.Accepted));

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Detection));
            Assert.That(_drive.Ledger.Find(woken)?.Outcomes, Is.Empty);
            Assert.That(_drive.Logger.Lines.Select(line => line.Text),
                Does.Contain(MessageText.Format(EventLedgerMessage.OtherArea, elsewhere)));
        });
    }

    /// <summary>An outcome for another open event is written on its own record, and never moves the camera.</summary>
    [Test]
    public void AnOutcomeForAnotherOpenEvent_IsWrittenOnItsRecord()
    {
        var (first, second) = TwoOpenEvents();

        _drive.Outcome(first, OutcomeKind.Accepted);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Detection));
            Assert.That(_drive.Ledger.Driving, Is.EqualTo(second));
            Assert.That(_drive.Ledger.Find(first)?.Outcomes, Is.EqualTo(new[] { OutcomeKind.Accepted }));
        });
    }

    /// <summary>
    /// A danger for an event still open takes the camera to Alert even from Watching, and adds its cause.
    /// </summary>
    [Test]
    public void ADangerForAnOpenEvent_GoesToAlert_FromWatchingToo()
    {
        var woken = _drive.Wake();
        _drive.Feed(StateInput.PresenceGone(drivingEventAccepted: false));
        _drive.Feed(StateInput.ClearPeriodEnded());

        _drive.Outcome(woken, OutcomeKind.DangerConfirmed);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Alert));
            Assert.That(_drive.Ledger.Causes.Holds(woken), Is.True);
        });
    }

    /// <summary>A second danger adds its cause beside the first, never replacing it.</summary>
    [Test]
    public void ASecondDanger_AddsItsCause_BesideTheFirst()
    {
        var (first, second) = TwoOpenEvents();
        _drive.Outcome(first, OutcomeKind.DangerConfirmed);

        _drive.Outcome(second, OutcomeKind.DangerConfirmed);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Alert));
            Assert.That(_drive.Ledger.Causes.Holds(first) && _drive.Ledger.Causes.Holds(second), Is.True);
            Assert.That(_drive.Ledger.Causes.Count, Is.EqualTo(2));
        });
    }

    /// <summary>
    /// An event's Finished releases its own cause and no other: another event's danger and an authorised request stay,
    /// and so does Alert.
    /// </summary>
    [Test]
    public void Finished_ReleasesOnlyItsOwnCause()
    {
        var request = AlertRequestId.New();
        var (first, second) = TwoDangers();
        _drive.Control(request, AlertControlKind.Request);

        _drive.Outcome(second, OutcomeKind.Finished);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Alert));
            Assert.That(_drive.Ledger.Causes.Holds(second), Is.False);
            Assert.That(_drive.Ledger.Causes.Holds(first), Is.True);
            Assert.That(_drive.Ledger.Causes.Holds(request), Is.True);
        });
    }

    /// <summary>
    /// The last cause ended, by Finished or by a clear, takes the camera out of Alert through Recovery.
    /// </summary>
    [Test]
    public void TheLastCauseEnded_LeavesAlertThroughRecovery()
    {
        var request = AlertRequestId.New();
        var woken = _drive.Wake();
        _drive.Outcome(woken, OutcomeKind.DangerConfirmed);
        _drive.Control(request, AlertControlKind.Request);

        _drive.Outcome(woken, OutcomeKind.Finished);
        var afterFinished = _drive.State;
        _drive.Control(request, AlertControlKind.Clear);

        Assert.Multiple(() =>
        {
            Assert.That(afterFinished, Is.EqualTo(OperatingState.Alert));
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Recovery));
            Assert.That(_drive.Ledger.Causes.Count, Is.Zero);
        });
    }

    /// <summary>A clear ends only the request it names; another request stays, and so does Alert.</summary>
    [Test]
    public void AClear_EndsOnlyItsRequest()
    {
        var first = AlertRequestId.New();
        var second = AlertRequestId.New();
        _drive.Control(first, AlertControlKind.Request);
        _drive.Control(second, AlertControlKind.Request);

        _drive.Control(first, AlertControlKind.Clear);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Alert));
            Assert.That(_drive.Ledger.Causes.Holds(first), Is.False);
            Assert.That(_drive.Ledger.Causes.Holds(second), Is.True);
        });
    }

    /// <summary>
    /// A request cleared before it arrives stays closed: the late request is ignored, and nothing alerts.
    /// </summary>
    [Test]
    public void AClearBeforeItsRequest_KeepsTheLateRequestOut()
    {
        var request = AlertRequestId.New();

        _drive.Control(request, AlertControlKind.Clear);
        _drive.Control(request, AlertControlKind.Request);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Watching));
            Assert.That(_drive.Ledger.Causes.Holds(request), Is.False);
        });
    }

    /// <summary>
    /// A ledger made again over the same store of closed requests still ignores the late request. This proves the
    /// ledger keeps no marker of its own when it is recreated, not that a marker survives a restart of the process.
    /// </summary>
    [Test]
    public void ARecreatedLedger_OverTheSameStore_StillIgnoresTheLateRequest()
    {
        var closed = new ClosedRequests();
        var request = AlertRequestId.New();
        using (var first = LedgerDrive.Watching(closed))
            first.Control(request, AlertControlKind.Clear);

        using var recreated = LedgerDrive.Watching(closed);
        recreated.Control(request, AlertControlKind.Request);

        Assert.Multiple(() =>
        {
            Assert.That(recreated.State, Is.EqualTo(OperatingState.Watching));
            Assert.That(recreated.Ledger.Causes.Holds(request), Is.False);
        });
    }

    /// <summary>
    /// A request repeated adds no second cause, and a clear repeated, or of a cause gone, changes nothing.
    /// </summary>
    [Test]
    public void ARepeatedRequestOrClear_ChangesNothing()
    {
        var request = AlertRequestId.New();
        var woken = _drive.Wake();
        _drive.Outcome(woken, OutcomeKind.DangerConfirmed);
        _drive.Control(request, AlertControlKind.Request);
        _drive.Control(request, AlertControlKind.Request);
        var causesWithTheRepeat = _drive.Ledger.Causes.Count;

        _drive.Control(request, AlertControlKind.Clear);
        _drive.Control(request, AlertControlKind.Clear);

        Assert.Multiple(() =>
        {
            Assert.That(causesWithTheRepeat, Is.EqualTo(2));
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Alert));
            Assert.That(_drive.Ledger.Causes.Holds(woken), Is.True);
        });
    }

    /// <summary>
    /// No clear ends a danger: only the event's Finished does. A clear of a request the camera never heard of is
    /// logged, and the danger's Alert stays.
    /// </summary>
    [Test]
    public void AClear_NeverEndsADanger()
    {
        var woken = _drive.Wake();
        _drive.Outcome(woken, OutcomeKind.DangerConfirmed);
        var stranger = AlertRequestId.New();
        var unknown = new UnknownRequestHoles(stranger.ToString());

        _drive.Control(stranger, AlertControlKind.Clear);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(OperatingState.Alert));
            Assert.That(_drive.Ledger.Causes.Holds(woken), Is.True);
            Assert.That(_drive.Logger.Lines.Select(line => line.Text),
                Does.Contain(MessageText.Format(EventLedgerMessage.UnknownRequest, unknown)));
        });
    }

    /// <summary>
    /// Two open events: the first woke the camera and went quiet, and the second woke it again in Recovery and drives.
    /// </summary>
    private (DeviceEventId First, DeviceEventId Second) TwoOpenEvents()
    {
        var first = _drive.Wake();
        _drive.Feed(StateInput.PresenceGone(drivingEventAccepted: false));
        var second = _drive.Wake();
        return (first, second);
    }

    /// <summary>Two open events, each with its danger confirmed, the camera in Alert.</summary>
    private (DeviceEventId First, DeviceEventId Second) TwoDangers()
    {
        var (first, second) = TwoOpenEvents();
        _drive.Outcome(first, OutcomeKind.DangerConfirmed);
        _drive.Outcome(second, OutcomeKind.DangerConfirmed);
        return (first, second);
    }
}
