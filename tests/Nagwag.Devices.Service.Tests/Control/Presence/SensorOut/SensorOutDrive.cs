using System.Diagnostics;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Tests.Control.Events.InFault;
using Nagwag.Testing.Clocks;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence.SensorOut;

/// <summary>
/// The whole controller with a presence sensor a test can break, and people who come and go four metres off, so never
/// in the interaction zone. Its clock never overtakes a turn of the head or a read that is still at work.
/// </summary>
internal sealed class SensorOutDrive : IAsyncDisposable
{
    /// <summary>How long somebody who passes by is in view.</summary>
    private static readonly TimeSpan Passing = TimeSpan.FromSeconds(2);

    /// <summary>The quiet after each of them, so each comes three minutes after the one before.</summary>
    private static readonly TimeSpan Quiet = TimeSpan.FromSeconds(178);

    /// <summary>How long a call may take, in real time.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>One reading of the sensors at the default sample period.</summary>
    private static readonly TimeSpan Sample = new ControllerOptions().PresenceSamplePeriod;

    /// <summary>The deadlines of the calls the controller makes by itself: a turn of the head, and a read.</summary>
    private static readonly TimeSpan[] Deadlines =
        [new CameraOptions().AimDeadline, new PresenceOptions().ReadDeadline];

    private readonly DeadlineClock _clock = new(NineAtNight);

    /// <summary>The controller and everything it reads, on a clock that knows which calls are still at work.</summary>
    public SensorOutDrive() => Rig = new ControllerRig(_clock);

    /// <summary>The controller and everything it reads.</summary>
    public ControllerRig Rig { get; }

    /// <summary>The events the camera opened so far, in order, by the ledger's own lines.</summary>
    public IReadOnlyList<DeviceEventId> Opened =>
        [.. OpenedEvents.LinesIn(Rig.LedgerLogger).Select(OpenedEvents.IdIn)];

    /// <summary>This sensor can't be read from now on, and its health check says so.</summary>
    public async Task BreakAsync(DevicePart part)
    {
        Rig.Presence.Answer(new PartHealth(part, PartCondition.Unavailable, PartReason.NoResponse));
        await Rig.Register.RefreshAsync(CancellationToken.None);
    }

    /// <summary>Somebody is in view of both sensors for this long, and still is when this returns.</summary>
    public Task StayAsync(TimeSpan time) =>
        ReadForAsync(new PresenceReading(new RadarReading(true, 4), new HeatReading(true)), time);

    /// <summary>Somebody comes into view, and is still there when this returns.</summary>
    public Task ComeAsync() => StayAsync(Passing);

    /// <summary>Nobody is in view until the next one is due.</summary>
    public Task LeaveAsync() => ReadForAsync(Nobody(), Quiet);

    /// <summary>This many people pass by, each three minutes after the one before.</summary>
    public async Task PassByAsync(int people)
    {
        for (var person = 0; person < people; person++)
        {
            await ComeAsync();
            await LeaveAsync();
        }
    }

    /// <summary>The board says this of an event, which brings the camera to this state.</summary>
    public async Task SayAsync(DeviceEventId visit, OutcomeKind outcome, OperatingState brings)
    {
        Rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, outcome));
        await Rig.UntilAsync(brings);
        await Rig.SettleAsync();
    }

    /// <summary>Stops the controller and lets go of what it held.</summary>
    public ValueTask DisposeAsync() => Rig.DisposeAsync();

    /// <summary>
    /// The sensors read this for this long, a sample at a time, and the controller has taken all it was told.
    /// </summary>
    private async Task ReadForAsync(PresenceReading reading, TimeSpan time)
    {
        for (var passed = TimeSpan.Zero; passed < time; passed += Sample)
        {
            await UntilNoCallRunsAsync();
            await Rig.ReadOnceAsync(reading);
        }

        await Rig.SettleAsync();
    }

    /// <summary>
    /// Waits for the call still at work, since a clock moved on past it would make it late and mark its part down.
    /// </summary>
    private async Task UntilNoCallRunsAsync()
    {
        // It yields instead of sleeping, since some minutes are hundreds of readings.
        var waited = Stopwatch.StartNew();
        while (Deadlines.Any(_clock.Runs))
        {
            Assert.That(waited.Elapsed, Is.LessThan(Patience), "The call at work never ended.");
            await Task.Yield();
        }
    }
}
