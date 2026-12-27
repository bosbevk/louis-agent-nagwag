using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Tests.Control.Events.InFault;
using Nagwag.Devices.Service.Tests.Control.Presence.SensorOut;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Events.Opened;

/// <summary>
/// Somebody who comes while the parts are checked, through the whole controller: after a fault their event is written
/// down with its own time and holds nothing up, and before the service's first check nobody is looked for yet.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class VisitInBootTests : IAsyncDisposable
{
    /// <summary>How long nobody is in view between two visits, long enough for the first to be gone.</summary>
    private static readonly TimeSpan Quiet = TimeSpan.FromSeconds(12);

    /// <summary>How long somebody is in view, or the check goes on without them.</summary>
    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1.5);

    private readonly SensorOutDrive _eye = new();

    /// <summary>The check that finds the camera well again, held with Boot's own.</summary>
    private Task _mending = Task.CompletedTask;

    /// <summary>The controller and everything it reads.</summary>
    private ControllerRig Rig => _eye.Rig;

    /// <summary>Lets a check still held go, stops the controller and lets its parts go.</summary>
    [TearDown]
    public async ValueTask DisposeAsync()
    {
        Rig.Presence.Checks.LetGo();
        await _mending;
        await _eye.DisposeAsync();
    }

    /// <summary>
    /// Somebody comes and goes while the check after a fault still runs. The camera watches as soon as the check ends,
    /// their event waits with the time they were sensed, and whoever comes next has an event of their own.
    /// </summary>
    [Test]
    public async Task SomebodySeenAndGoneInBoot_HasAnEventThatWaits_AndTheNextOneHasTheirOwn()
    {
        await Rig.StartWatchingAsync();
        await MendIntoAHeldCheckAsync();

        var checkedFrom = Rig.Clock.GetUtcNow();
        await Rig.ReadForAsync(Radar(4), AMoment);
        var goneAt = Rig.Clock.GetUtcNow();
        await Rig.ReadForAsync(Nobody(), AMoment);
        var whileChecked = Rig.States.Current;
        await EndTheCheckAsync();
        await Rig.SettleAsync();

        var inWatching = Rig.NewestEvent.In(Rig.States.Current);
        Assert.That(inWatching, Is.Not.Null, "Somebody who came in Boot was never noted.");
        await _eye.QuietAsync(Quiet);
        var afterAQuiet = Rig.States.Current;
        await _eye.ComeAsync();

        Assert.Multiple(() =>
        {
            Assert.That(whileChecked, Is.EqualTo(Boot));
            Assert.That(inWatching?.NoticedAtUtc, Is.InRange(checkedFrom, goneAt), "The time they were sensed.");
            Assert.That(inWatching?.IsDriving, Is.False);
            Assert.That(inWatching?.EventId, Is.EqualTo(_eye.Opened[0]));
            Assert.That(afterAQuiet, Is.EqualTo(Watching), "The event from Boot woke nothing.");
        });
        AssertOneFromBootAndOneThatDrives();
    }

    /// <summary>
    /// Somebody who comes while the check runs and stays has two events, the one from Boot and the one that wakes the
    /// camera once it watches, and the second drives.
    /// </summary>
    [Test]
    public async Task SomebodyWhoComesInBootAndStays_IsWrittenDownAgain_InWatching()
    {
        await Rig.StartWatchingAsync();
        await MendIntoAHeldCheckAsync();

        await Rig.ReadForAsync(Radar(4), AMoment);
        await EndTheCheckAsync();
        await _eye.ComeAsync();

        AssertOneFromBootAndOneThatDrives();
    }

    /// <summary>
    /// While the service's first check still runs, the sensors aren't read at all, so somebody in view then has their
    /// one event once the camera watches.
    /// </summary>
    [Test]
    public async Task BeforeTheFirstCheckEnds_NoSensorIsRead()
    {
        Rig.Presence.Checks.Hold();
        Rig.Presence.Sense(Radar(4));
        await Rig.StartAsync();
        Rig.Signal.Open();
        await UntilAsync(() => Rig.Presence.Checks.Reached > 0, "The first check");

        await Rig.PassTimeAsync(TimeSpan.FromSeconds(4));
        var readInBoot = Rig.Presence.Reads.Reached;
        var stateThen = Rig.States.Current;
        await EndTheCheckAsync();
        await _eye.ComeAsync();

        Assert.Multiple(() =>
        {
            Assert.That(stateThen, Is.EqualTo(Boot));
            Assert.That(readInBoot, Is.Zero);
            Assert.That(LinesWithoutSensors(), Is.EqualTo(LinesOf(Watching)));
        });
        _eye.AssertOpened(1, Detection, drives: 0);
    }

    /// <summary>
    /// The camera's module fails and a health check finds it well again, so the camera is in Boot, whose own check is
    /// held until the test lets it go.
    /// </summary>
    private async Task MendIntoAHeldCheckAsync()
    {
        Rig.Register.MarkDown(DevicePart.CameraModule, PartReason.NoResponse);
        await Rig.UntilAsync(Fault);
        await Rig.SettleAsync();

        // The camera's answer alone ends the fault, so the presence sensors' check stays held in this check too.
        Rig.Presence.Checks.Hold();
        var reached = Rig.Presence.Checks.Reached;
        _mending = Rig.Register.RefreshAsync(CancellationToken.None);
        await Rig.UntilAsync(Boot);
        await UntilAsync(() => Rig.Presence.Checks.Reached >= reached + 2, "Boot's own check");
    }

    /// <summary>The check held ends well, and the camera watches.</summary>
    private async Task EndTheCheckAsync()
    {
        Rig.Presence.Checks.LetGo();
        await Rig.UntilAsync(Watching);
    }

    /// <summary>
    /// The camera wrote down one event in Boot and one in Watching, which drives it, and no call was late.
    /// </summary>
    private void AssertOneFromBootAndOneThatDrives()
    {
        _eye.AssertOpened(2, Detection, drives: 1);
        Assert.That(LinesWithoutSensors(), Is.EqualTo(LinesOf(Boot, Watching)));
    }

    /// <summary>Each line the ledger wrote of an event opened, up to the sensors that noticed it.</summary>
    private IEnumerable<string> LinesWithoutSensors() =>
        OpenedEvents.LinesIn(Rig.LedgerLogger).Select(line => line.Split(", noticed by ")[0]);

    /// <summary>What those lines must be when the events opened so far were noticed in these states.</summary>
    private IEnumerable<string> LinesOf(params OperatingState[] noticedIn) =>
        _eye.Opened.Zip(noticedIn, (id, state) => $"The camera opened event {id} in {state}");
}
