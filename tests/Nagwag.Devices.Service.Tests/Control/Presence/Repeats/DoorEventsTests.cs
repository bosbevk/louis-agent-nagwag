using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Tests.Control.Events.InFault;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Repeats;

/// <summary>
/// A visitor who leaves the door, through the whole controller: whoever comes just after them has an event of their
/// own, and the visitor who only steps back has one more, never two.
/// </summary>
public sealed class DoorEventsTests
{
    private ControllerRig _rig = null!;

    /// <summary>A camera that watches.</summary>
    [SetUp]
    public async Task SetUp()
    {
        _rig = new ControllerRig();
        await _rig.StartWatchingAsync();
    }

    /// <summary>Stops the controller and lets its parts go.</summary>
    [TearDown]
    public async Task TearDown() => await _rig.DisposeAsync();

    /// <summary>
    /// A visitor at the door goes, and somebody else comes eight seconds later: each has an event, while an older
    /// event holds the camera in Verification and the board has confirmed only the visitor's, which waits.
    /// </summary>
    [Test]
    public async Task SomebodyJustAfterAVisitorAtTheDoor_HasTheirOwnEvent_WhileAnOlderOneIsVerified()
    {
        await ReadAsync(4, 2);
        var older = Newest();
        await SayAsync(older, OutcomeKind.Accepted);
        await ReadNobodyAsync(12);

        await ReadAsync(2, 5);
        await SayAsync(Newest(), OutcomeKind.Accepted, OutcomeKind.Confirmed);
        await SomebodyElseAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_rig.States.Current, Is.EqualTo(Verification));
            Assert.That(_rig.Ledger.Driving, Is.EqualTo(older));
            Assert.That(OpenedEvents.LinesIn(_rig.LedgerLogger), Has.Count.EqualTo(3));
        });
    }

    /// <summary>
    /// The same, while the visitor's own event drives and waits for the board, which confirmed somebody before them.
    /// </summary>
    [Test]
    public async Task SomebodyJustAfterAVisitorAtTheDoor_HasTheirOwnEvent_WhileTheVisitorsDrives()
    {
        await ReadAsync(4, 2);
        await SayAsync(Newest(), OutcomeKind.Accepted, OutcomeKind.Confirmed);
        await ReadNobodyAsync(12);

        await ReadAsync(2, 5);
        var visitors = Newest();
        await SomebodyElseAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_rig.States.Current, Is.EqualTo(Detection));
            Assert.That(_rig.Ledger.Driving, Is.EqualTo(visitors));
            Assert.That(OpenedEvents.LinesIn(_rig.LedgerLogger), Has.Count.EqualTo(3));
        });
    }

    /// <summary>
    /// A confirmed visitor steps back from the door and stays in view: the camera recovers, and they have exactly one
    /// event more, noticed there.
    /// </summary>
    [Test]
    public async Task AConfirmedVisitorWhoStepsBack_HasOneMoreEvent()
    {
        await ReadAsync(2, 2);
        await SayAsync(Newest(), OutcomeKind.Accepted, OutcomeKind.Confirmed);
        await ReadAsync(2, 3);
        Assert.That(_rig.States.Current, Is.EqualTo(Interaction), "The visitor is at the door.");

        await ReadAsync(4, 25);

        var lines = OpenedEvents.LinesIn(_rig.LedgerLogger);
        Assert.Multiple(() =>
        {
            Assert.That(lines, Has.Count.EqualTo(2));
            Assert.That(lines[^1], Is.EqualTo(OpenedEvents.LineOf(Newest(), Recovery)));
        });
    }

    /// <summary>Eight seconds of nobody, and then somebody else in view for seven.</summary>
    private async Task SomebodyElseAsync()
    {
        await ReadNobodyAsync(8);
        await ReadAsync(4, 7);
    }

    /// <summary>The board says these of this event, and the camera has read them all.</summary>
    private async Task SayAsync(DeviceEventId id, params OutcomeKind[] outcomes)
    {
        // Queued as the flow's reader does, so they are known to be read though the state may stay as it was.
        foreach (var outcome in outcomes)
            _rig.Queue.Write(new ControlInput.FromFlow(new FlowInput.EventOutcome(id, Area, outcome)));
        await _rig.SettleAsync();
    }

    /// <summary>
    /// The radar reads somebody this far away for this many seconds, and the camera takes each reading before the next,
    /// since one can change the state.
    /// </summary>
    private async Task ReadAsync(double metres, double seconds)
    {
        for (var passed = 0.0; passed < seconds; passed += 0.5)
        {
            await _rig.ReadOnceAsync(Radar(metres));
            await _rig.SettleAsync();
        }
    }

    /// <summary>Neither sensor senses anyone for this many seconds.</summary>
    private async Task ReadNobodyAsync(double seconds)
    {
        await _rig.ReadForAsync(Nobody(), TimeSpan.FromSeconds(seconds));
        await _rig.SettleAsync();
    }

    /// <summary>The event opened last.</summary>
    private DeviceEventId Newest() => OpenedEvents.IdIn(OpenedEvents.LinesIn(_rig.LedgerLogger)[^1]);
}
