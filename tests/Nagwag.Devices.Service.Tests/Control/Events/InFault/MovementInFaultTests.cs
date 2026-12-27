using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.State;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Events.InFault;

/// <summary>
/// A camera that stands in Fault, its sensors still well, writes down each movement as an event, through the whole
/// controller. Fault goes on as it was, with the work that runs in it.
/// </summary>
public sealed class MovementInFaultTests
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
    /// Six movements four minutes apart, each ten seconds long, are six events, each with an id of its own and noticed
    /// in Fault, and Fault is never left.
    /// </summary>
    [Test]
    public async Task SixMovements_FourMinutesApart_AreSixLines_EachSayingFault()
    {
        var fault = await FailTheCameraAsync();

        for (var movement = 0; movement < 6; movement++)
        {
            await _rig.ReadForAsync(Radar(4), TimeSpan.FromSeconds(10));
            await _rig.ReadForAsync(Nobody(), TimeSpan.FromSeconds(230));
        }

        await _rig.SettleAsync();

        var lines = OpenedEvents.LinesIn(_rig.LedgerLogger);
        var ids = lines.Select(OpenedEvents.IdIn).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(lines, Has.Count.EqualTo(6));
            Assert.That(ids, Is.Unique);
            Assert.That(lines, Is.EqualTo(ids.Select(id => OpenedEvents.LineOf(id, Fault))));
            Assert.That(_rig.States.Ticket, Is.EqualTo(fault), "Fault all along.");
            Assert.That(_rig.Logger.Lines.Select(line => line.Text),
                Has.None.Contains($"has no row for {nameof(InputKind.PresenceSensed)}"));
        });
    }

    /// <summary>
    /// Ten visitors of ten seconds, each fifty seconds after the one before was last seen, are ten events with an id of
    /// their own, and Fault is never left.
    /// </summary>
    [Test]
    public async Task TenVisitors_FiftySecondsApart_AreTenEvents()
    {
        var fault = await FailTheCameraAsync();

        for (var visitor = 0; visitor < 10; visitor++)
        {
            await _rig.ReadForAsync(Radar(4), TimeSpan.FromSeconds(10));
            await _rig.ReadForAsync(Nobody(), TimeSpan.FromSeconds(50));
        }

        await _rig.SettleAsync();

        var ids = OpenedEvents.LinesIn(_rig.LedgerLogger).Select(OpenedEvents.IdIn).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(ids, Has.Count.EqualTo(10));
            Assert.That(ids, Is.Unique);
            Assert.That(_rig.States.Ticket, Is.EqualTo(fault), "Fault all along.");
        });
    }

    /// <summary>
    /// Work that runs in Fault, such as a trial's picture, goes on when somebody is noticed: exactly one event opens,
    /// and the ticket the work holds is still the current one.
    /// </summary>
    [Test]
    public async Task WorkUnderFaultsTicket_IsNotCalledOff_ByAMovement()
    {
        var fault = await FailTheCameraAsync();
        var taken = _rig.Work.TryTake(CameraJob.Capture, fault, CancellationToken.None, out var work, out _);
        Assert.That(taken, Is.True, "The camera was free for the work.");

        using (work)
        {
            // The second reading says that the first one's word is queued.
            await _rig.ReadOnceAsync(Radar(4));
            await _rig.ReadOnceAsync(Radar(4));
            await _rig.SettleAsync();

            Assert.Multiple(() =>
            {
                Assert.That(OpenedEvents.LinesIn(_rig.LedgerLogger), Has.Count.EqualTo(1));
                Assert.That(_rig.States.Ticket, Is.EqualTo(fault));
                Assert.That(work!.IsCancellationRequested, Is.False, "The work goes on.");
            });
        }

        _rig.Work.Free();
    }

    /// <summary>Somebody who stands there for a minute, a reading every half second, is one event.</summary>
    [Test]
    public async Task SomebodyStandingThereForAMinute_IsOneEvent()
    {
        await FailTheCameraAsync();

        await _rig.ReadForAsync(Radar(4), TimeSpan.FromMinutes(1));
        await _rig.SettleAsync();

        Assert.That(OpenedEvents.LinesIn(_rig.LedgerLogger), Has.Count.EqualTo(1));
    }

    /// <summary>
    /// A camera that fails while somebody is there opens a second event for the same visit: the first was noticed in
    /// Watching, and the second in Fault.
    /// </summary>
    [Test]
    public async Task ACameraThatFails_WhileSomebodyIsThere_OpensASecondEvent()
    {
        var first = await _rig.WakeAsync(Radar(4));

        await FailTheCameraAsync();
        await _rig.ReadForAsync(Radar(4), TimeSpan.FromSeconds(5));
        await _rig.SettleAsync();

        var lines = OpenedEvents.LinesIn(_rig.LedgerLogger);
        var newest = OpenedEvents.IdIn(lines[^1]);
        Assert.Multiple(() =>
        {
            Assert.That(lines, Is.EqualTo(new[]
            {
                OpenedEvents.LineOf(first, Watching), OpenedEvents.LineOf(newest, Fault)
            }));
            Assert.That(newest, Is.Not.EqualTo(first));
        });
    }

    /// <summary>The camera's module fails, which takes the camera to Fault; answers Fault's ticket.</summary>
    private async Task<StateTicket> FailTheCameraAsync()
    {
        _rig.Register.MarkDown(DevicePart.CameraModule, PartReason.NoResponse);
        await _rig.UntilAsync(Fault);
        await _rig.SettleAsync();
        return _rig.States.Ticket;
    }
}
