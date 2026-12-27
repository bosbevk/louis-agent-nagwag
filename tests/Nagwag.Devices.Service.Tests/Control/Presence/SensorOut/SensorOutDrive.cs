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
    private static readonly (string Call, TimeSpan Length)[] Deadlines =
    [
        ("a turn of the head", new CameraOptions().AimDeadline),
        ("a read of the sensors", new PresenceOptions().ReadDeadline)
    ];

    private readonly DeadlineClock _clock = new(NineAtNight);

    /// <summary>The controller and everything it reads, on a clock that knows which calls are still at work.</summary>
    public SensorOutDrive() => Rig = new ControllerRig(_clock);

    /// <summary>The controller and everything it reads.</summary>
    public ControllerRig Rig { get; }

    /// <summary>The events the camera opened so far, in order, by the ledger's own lines.</summary>
    public IReadOnlyList<DeviceEventId> Opened =>
        [.. OpenedEvents.LinesIn(Rig.LedgerLogger).Select(OpenedEvents.IdIn)];

    /// <summary>This sensor can't be read from now on, and its health check says so.</summary>
    public Task BreakAsync(DevicePart part) =>
        AnswerAsync(new PartHealth(part, PartCondition.Unavailable, PartReason.NoResponse));

    /// <summary>This sensor can be read again, and its health check says so.</summary>
    public Task MendAsync(DevicePart part) => AnswerAsync(PartHealth.Ok(part));

    /// <summary>
    /// With the radar out, the motion sensor can't be read for five seconds either, so the camera is in Fault, and then
    /// it is back. The camera watches again, and from there goes on to this state.
    /// </summary>
    public async Task FailBrieflyAsync(OperatingState thenIn)
    {
        await BreakAsync(DevicePart.HeatSensor);
        await Rig.UntilAsync(OperatingState.Fault);
        await QuietAsync(TimeSpan.FromSeconds(5));

        await MendAsync(DevicePart.HeatSensor);
        await Rig.UntilAsync(thenIn);
        await Rig.SettleAsync();
    }

    /// <summary>Somebody is in view of both sensors for this long, and still is when this returns.</summary>
    public Task StayAsync(TimeSpan time) =>
        ReadForAsync(new PresenceReading(new RadarReading(true, 4), new HeatReading(true)), time);

    /// <summary>Somebody comes into view, and is still there when this returns.</summary>
    public Task ComeAsync() => StayAsync(Passing);

    /// <summary>Nobody is in view until the next one is due.</summary>
    public Task LeaveAsync() => QuietAsync(Quiet);

    /// <summary>Nobody is in view for this long.</summary>
    public Task QuietAsync(TimeSpan time) => ReadForAsync(Nobody(), time);

    /// <summary>This many people pass by, each three minutes after the one before.</summary>
    public async Task PassByAsync(int people)
    {
        for (var person = 0; person < people; person++)
        {
            await ComeAsync();
            await LeaveAsync();
        }
    }

    /// <summary>The board says this of an event, and the camera is in this state once it has read it.</summary>
    public Task SayAsync(DeviceEventId visit, OutcomeKind outcome, OperatingState thenIn) =>
        SayAsync(new FlowInput.EventOutcome(visit, Area, outcome), thenIn);

    /// <summary>
    /// The board asks for the alert, or ends that request, and the camera is in this state once it has read it.
    /// </summary>
    public Task SayAsync(AlertRequestId request, AlertControlKind kind, OperatingState thenIn) =>
        SayAsync(new FlowInput.AlertControl(request, kind), thenIn);

    /// <summary>
    /// The camera opened this many events, each with its own id, and stands in this state, with no call late. When the
    /// test says which of them drives it, counted from none, that one does.
    /// </summary>
    public void AssertOpened(int count, OperatingState stands, int? drives = null)
    {
        var opened = Opened;
        Assert.Multiple(() =>
        {
            Assert.That(opened, Has.Count.EqualTo(count));
            Assert.That(opened, Is.Unique);
            Assert.That(Rig.States.Current, Is.EqualTo(stands));
            Assert.That(Rig.OverdueLogger.Lines, Is.Empty, "No call ran past its deadline.");
            if (drives is { } driving)
                Assert.That(Rig.Ledger.Driving, Is.EqualTo(opened.ElementAtOrDefault(driving)));
        });
    }

    /// <summary>Stops the controller and lets go of what it held.</summary>
    public ValueTask DisposeAsync() => Rig.DisposeAsync();

    /// <summary>The sensors' health check answers this, and the camera's health has heard it.</summary>
    private async Task AnswerAsync(PartHealth health)
    {
        Rig.Presence.Answer(health);
        await Rig.Register.RefreshAsync(CancellationToken.None);
    }

    /// <summary>The board says this, and the camera is in this state once it has read it.</summary>
    private async Task SayAsync(FlowInput word, OperatingState thenIn)
    {
        // Queued as the flow's reader does, so it is known to be read though the state may stay as it was.
        Rig.Queue.Write(new ControlInput.FromFlow(word));
        await Rig.SettleAsync();
        Assert.That(Rig.States.Current, Is.EqualTo(thenIn), "The state after the board's word.");
    }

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
        while (Deadlines.Any(deadline => _clock.Runs(deadline.Length)))
        {
            if (waited.Elapsed > Patience)
                Assert.Fail($"The call at work never ended. {StillKept()}");
            await Task.Yield();
        }
    }

    /// <summary>Which deadlines are still kept, and what the camera's own work logged, as it rests as long.</summary>
    private string StillKept()
    {
        var kept = Deadlines.Where(deadline => _clock.Runs(deadline.Length))
            .Select(deadline => $"{deadline.Call}, {deadline.Length.TotalSeconds} s");
        var work = Rig.WorkLogger.Lines.Select(line => line.Text).DefaultIfEmpty("nothing");
        return $"""
            Its deadline is still kept: {string.Join("; ", kept)}.
            A rest as long looks the same; the camera's own work logged: {string.Join("; ", work)}.
            """;
    }
}
