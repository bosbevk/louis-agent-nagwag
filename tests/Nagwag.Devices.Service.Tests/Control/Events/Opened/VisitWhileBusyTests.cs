using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control.Events.InFault;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Control.Events.Opened;

/// <summary>
/// Somebody new while the camera is busy with an earlier visit: the ledger knows which visit has its event already, and
/// a new one's event waits, while the first goes on driving the camera, its head and its light as they were.
/// </summary>
public sealed class VisitWhileBusyTests
{
    private LedgerDrive _drive = null!;

    /// <summary>A camera waiting in Watching, with no event yet.</summary>
    [SetUp]
    public void SetUp() => _drive = LedgerDrive.Watching();

    /// <summary>The state's lease goes with the test.</summary>
    [TearDown]
    public void TearDown() => _drive.Dispose();

    /// <summary>
    /// A visit is new until its event is opened, by the wake that drives the camera and by a movement in Fault, whose
    /// event waits.
    /// </summary>
    [Test]
    public void AVisit_IsNew_OnlyUntilItsEventIsOpened()
    {
        var first = VisitOf(1);
        var second = VisitOf(2);

        var woken = _drive.Wake(first);
        var isFirstNew = _drive.Ledger.IsNewVisit(first);
        var isSecondNew = _drive.Ledger.IsNewVisit(second);

        _drive.Feed(StateInput.RequiredLost(afterFirstCheck: true));
        _drive.Feed(StateInput.PresenceSensed(isNewVisit: true), second);
        var isSecondStillNew = _drive.Ledger.IsNewVisit(second);

        Assert.Multiple(() =>
        {
            Assert.That(isFirstNew, Is.False, "The first, once it woke the camera.");
            Assert.That(isSecondNew, Is.True, "The second, before it was noticed.");
            Assert.That(_drive.State, Is.EqualTo(Fault));
            Assert.That(_drive.Newest?.EventId, Is.Not.EqualTo(woken), "The second has an event of its own.");
            Assert.That(isSecondStillNew, Is.False, "The second, once its event waits.");
        });
    }

    /// <summary>
    /// Two visits, and then the board accepts the first: it still drives, so the camera verifies it, and the second
    /// waits.
    /// </summary>
    [Test]
    public void TheBoardAcceptsTheFirstOfTwo_AndTheCameraVerifiesIt()
    {
        var first = _drive.Wake(VisitOf(1));
        _drive.Feed(StateInput.PresenceSensed(isNewVisit: true), VisitOf(2));

        _drive.Outcome(first, OutcomeKind.Accepted);

        Assert.Multiple(() =>
        {
            Assert.That(OpenedEvents.LinesIn(_drive.Logger), Has.Count.EqualTo(2));
            Assert.That(_drive.Ledger.Driving, Is.EqualTo(first));
            Assert.That(_drive.State, Is.EqualTo(Verification));
            Assert.That(_drive.Newest?.IsDriving, Is.False, "The second waits.");
        });
    }

    /// <summary>
    /// The ticket says the board has confirmed somebody only once the camera took such a word, for an event that waits
    /// too, and goes on saying so when that event is finished and the state is another.
    /// </summary>
    [Test]
    public void TheTicket_SaysTheBoardConfirmedSomebody_FromTheFirstWordTakenOn()
    {
        var atTheStart = _drive.States.Ticket.HasConfirmed;

        var first = _drive.Wake(VisitOf(1));
        _drive.Outcome(first, OutcomeKind.Confirmed);
        var afterARefusedWord = _drive.States.Ticket.HasConfirmed;

        _drive.Outcome(first, OutcomeKind.Accepted);
        _drive.Feed(StateInput.PresenceSensed(isNewVisit: true), VisitOf(2));
        var waiting = _drive.Newest!.EventId;
        _drive.Outcome(waiting, OutcomeKind.Accepted);
        _drive.Outcome(waiting, OutcomeKind.Confirmed);
        var afterAWaitingOne = _drive.States.Ticket.HasConfirmed;

        _drive.Outcome(waiting, OutcomeKind.Finished);
        _drive.Outcome(first, OutcomeKind.NotConfirmed);

        Assert.Multiple(() =>
        {
            Assert.That(waiting, Is.Not.EqualTo(first));
            Assert.That(_drive.State, Is.EqualTo(Recovery));
            Assert.That(atTheStart, Is.False, "At the start.");
            Assert.That(afterARefusedWord, Is.False, "After a word that was refused.");
            Assert.That(afterAWaitingOne, Is.True, "After a waiting event was confirmed.");
            Assert.That(_drive.States.Ticket.HasConfirmed, Is.True, "After that event finished.");
        });
    }

    /// <summary>
    /// A danger the board confirms brings the alert, and is no word that it confirmed somebody.
    /// </summary>
    [Test]
    public void ADangerAlone_IsNoWordThatTheBoardConfirmedSomebody()
    {
        var first = _drive.Wake(VisitOf(1));

        _drive.Outcome(first, OutcomeKind.DangerConfirmed);

        Assert.Multiple(() =>
        {
            Assert.That(_drive.State, Is.EqualTo(Alert));
            Assert.That(_drive.States.Ticket.HasConfirmed, Is.False);
        });
    }

    /// <summary>
    /// Somebody new is sensed just as the state changes, so that sighting is dropped with the state it was made in. The
    /// same visit heard again in the next state still has its event.
    /// </summary>
    [Test]
    public async Task ANewVisitSensedAsTheStateChanges_StillHasItsEvent()
    {
        await using var rig = new ControllerRig();
        await rig.StartWatchingAsync();
        var first = await rig.WakeAsync();
        var inDetection = rig.States.Ticket;

        var accepted = new FlowInput.EventOutcome(first, ControllerRig.Area, OutcomeKind.Accepted);
        rig.Queue.Write(new ControlInput.FromFlow(accepted));
        rig.Queue.Write(new ControlInput.Sensed(PresenceChange.Sensed, inDetection, VisitOf(2)));
        await rig.SettleAsync();
        var openedByTheLate = OpenedEvents.LinesIn(rig.LedgerLogger).Count - 1;

        rig.Queue.Write(new ControlInput.Sensed(PresenceChange.Sensed, rig.States.Ticket, VisitOf(2)));
        await rig.SettleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(rig.States.Current, Is.EqualTo(Verification));
            Assert.That(openedByTheLate, Is.Zero, "The late sighting was dropped.");
            Assert.That(OpenedEvents.LinesIn(rig.LedgerLogger), Has.Count.EqualTo(2));
            Assert.That(rig.Ledger.Driving, Is.EqualTo(first));
        });
    }

    /// <summary>
    /// Somebody new while the camera verifies the first with its light on: the light and the head are left alone, and
    /// no scene is read again.
    /// </summary>
    [Test]
    public async Task ANewVisit_LeavesTheLightAndTheHeadAsTheyWere()
    {
        var camera = new PretendCamera { Scene = SceneLight.Dark };
        await using var rig = await ControllerRig.WithLightsAsync(camera);
        await rig.StartWatchingAsync();
        await rig.VerifyAsync();
        await ControllerRig.UntilAsync(() => rig.Lights!.Hardware.IsLit, "The light on");
        await ControllerRig.UntilAsync(() => rig.TurnLogger.Lines.Count == 2, "Watching's off and the light's on");
        var ticket = rig.States.Ticket;
        var aim = camera.Aim;

        rig.Queue.Write(new ControlInput.Sensed(PresenceChange.Sensed, ticket, VisitOf(2)));
        await rig.SettleAsync();
        // Longer than the head rests at one angle of its sweep, so a sweep that began again would show.
        await rig.PassTimeAsync(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(OpenedEvents.LinesIn(rig.LedgerLogger), Has.Count.EqualTo(2));
            Assert.That(rig.States.Ticket, Is.EqualTo(ticket), "The state goes on, with the work that runs in it.");
            Assert.That(rig.Lights!.Hardware.IsLit, Is.True);
            Assert.That(rig.TurnLogger.Lines, Has.Count.EqualTo(2), "Nothing switched the light.");
            Assert.That(rig.LightsLogger.Lines, Is.Empty, "The controller never thought of the light again.");
            Assert.That(camera.SceneReads, Is.EqualTo(1));
            Assert.That(camera.Aim, Is.EqualTo(aim));
        });
    }

    /// <summary>The radar sees somebody at nine at night, in the visit with this number.</summary>
    private static Sighting VisitOf(long visit) => new(ControllerRig.NineAtNight, [DevicePart.Radar], visit);
}
