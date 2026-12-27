using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Events.InFault;

/// <summary>
/// A camera that goes into Fault and back three times while somebody stands there all along, through the whole
/// controller: how many events one visit makes, and which of them drives after each return.
/// </summary>
public sealed class RoundsThroughFaultTests
{
    /// <summary>How often the camera fails and is mended again.</summary>
    private const int Rounds = 3;

    /// <summary>How long the sensors go on reading somebody in each state the camera stays in.</summary>
    private static readonly TimeSpan InEachState = TimeSpan.FromSeconds(5);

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
    /// With no event accepted, the visit is seven events: the first, one in each Fault and one after each return. None
    /// is forgotten, so an outcome for the very first is still taken at the end.
    /// </summary>
    [Test]
    public async Task ThreeRounds_WithNoEventAccepted_AreSevenEvents_AndTheFirstStillTakesAnOutcome()
    {
        await StandThereAsync();
        for (var round = 0; round < Rounds; round++)
        {
            await FailTheCameraAsync();
            await StandThereAsync();
            await MendTheCameraAsync();
            await StandThereAsync();
        }

        var lines = OpenedEvents.LinesIn(_rig.LedgerLogger);
        var ids = lines.Select(OpenedEvents.IdIn).ToList();
        await AcceptAsync(ids[0]);

        OperatingState[] noticedIn = [Watching, Fault, Watching, Fault, Watching, Fault, Watching];
        Assert.Multiple(() =>
        {
            Assert.That(lines, Has.Count.EqualTo(7));
            Assert.That(ids, Is.Unique);
            Assert.That(lines, Is.EqualTo(ids.Zip(noticedIn, OpenedEvents.LineOf)));
            Assert.That(_rig.Ledger.Find(ids[0])?.Outcomes, Is.EqualTo(new[] { OutcomeKind.Accepted }),
                "The first event's outcome is taken.");
        });
    }

    /// <summary>
    /// With the first event and the one from each Fault accepted, the visit is seven events too. After each return the
    /// one from that Fault has its turn and drives, and the camera, which looks afresh, notes somebody once more.
    /// </summary>
    [Test]
    public async Task ThreeRounds_WithEachEventFromFaultAccepted_AreSevenEvents_AndTheOneFromFaultDrives()
    {
        await StandThereAsync();
        await AcceptAsync(Newest());
        var fromFault = new List<(OperatingState, DeviceEventId?)>();
        var afterReturn = new List<(OperatingState, DeviceEventId?)>();
        for (var round = 0; round < Rounds; round++)
        {
            await FailTheCameraAsync();
            await StandThereAsync();
            var noticed = Newest();
            await AcceptAsync(noticed);
            fromFault.Add((Verification, noticed));

            await MendTheCameraAsync();
            await StandThereAsync();
            afterReturn.Add((_rig.States.Current, _rig.Ledger.Driving));
        }

        var lines = OpenedEvents.LinesIn(_rig.LedgerLogger);
        var ids = lines.Select(OpenedEvents.IdIn).ToList();
        OperatingState[] noticedIn = [Watching, Fault, Verification, Fault, Verification, Fault, Verification];
        Assert.Multiple(() =>
        {
            Assert.That(lines, Has.Count.EqualTo(7));
            Assert.That(ids, Is.Unique);
            Assert.That(lines, Is.EqualTo(ids.Zip(noticedIn, OpenedEvents.LineOf)));
            Assert.That(afterReturn, Is.EqualTo(fromFault), "The event from each Fault drives after it.");
        });
    }

    /// <summary>
    /// Somebody stands there for a while, read again and again, until the camera has taken what the sensors said.
    /// </summary>
    private async Task StandThereAsync()
    {
        await _rig.ReadForAsync(Radar(4), InEachState);
        await _rig.SettleAsync();
    }

    /// <summary>The camera's module fails, which takes the camera to Fault.</summary>
    private async Task FailTheCameraAsync()
    {
        _rig.Register.MarkDown(DevicePart.CameraModule, PartReason.NoResponse);
        await _rig.UntilAsync(Fault);
        await _rig.SettleAsync();
    }

    /// <summary>
    /// A health check finds the module well again, so Boot's check passes and the camera is out of Fault, with
    /// whatever its return to Watching led to done.
    /// </summary>
    private async Task MendTheCameraAsync()
    {
        await _rig.Register.RefreshAsync(CancellationToken.None);
        await UntilAsync(() => _rig.States.Current is not (Fault or Boot), "The camera's return");
        await _rig.SettleAsync();
    }

    /// <summary>The board accepts this event, and the camera has read its word.</summary>
    private async Task AcceptAsync(DeviceEventId id)
    {
        // Queued as the flow's reader does, so what comes of it is settled whether the outcome is taken or refused.
        _rig.Queue.Write(new ControlInput.FromFlow(new FlowInput.EventOutcome(id, Area, OutcomeKind.Accepted)));
        await _rig.SettleAsync();
    }

    /// <summary>The event opened last.</summary>
    private DeviceEventId Newest() => OpenedEvents.IdIn(OpenedEvents.LinesIn(_rig.LedgerLogger)[^1]);
}
