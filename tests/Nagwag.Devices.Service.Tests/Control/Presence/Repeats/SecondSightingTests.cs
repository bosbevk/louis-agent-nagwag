using System.Diagnostics;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes.Presence;
using Nagwag.Devices.Service.State;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Repeats;

/// <summary>
/// A second movement in the same state is said again, and in a state that already looks at somebody, or stands in its
/// alert, it changes nothing: not the state, not the event that drives it and not the newest event.
/// </summary>
public sealed class SecondSightingTests
{
    /// <summary>How many readings, half a second apart, lie between two movements three minutes apart.</summary>
    private const int QuietReadings = 359;

    /// <summary>How long the test waits, in real time, for a reading.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>What an input made in a state already over leaves on the controller's log.</summary>
    private const string Dropped = "was made in the camera's state";

    private ControllerRig _rig = null!;
    private StateTicket _over = null!;

    /// <summary>A camera that watches, and the ticket of the state it left to get there.</summary>
    [SetUp]
    public async Task SetUp()
    {
        _rig = new ControllerRig();
        _over = _rig.States.Ticket;
        await _rig.StartWatchingAsync();
    }

    /// <summary>Stops the controller and lets its parts go.</summary>
    [TearDown]
    public async Task TearDown() => await _rig.DisposeAsync();

    /// <summary>
    /// With the radar out, the motion sensor feels somebody twice, three minutes apart. Both are said, and the camera
    /// stays in its state on the events it had.
    /// </summary>
    [TestCase(Detection)]
    [TestCase(Verification)]
    [TestCase(Tracking)]
    [TestCase(Interaction)]
    [TestCase(Alert)]
    public async Task ASecondSomebody_ChangesNothing(OperatingState state)
    {
        await ReachAsync(state);
        _rig.Register.MarkDown(DevicePart.Radar, PartReason.NoResponse);
        await SettleAsync();
        var before = SituationNow();
        var lines = _rig.SamplerLogger.Lines.Count;

        await ReadAsync(Motion(felt: true));
        await UntilAsync(() => _rig.SamplerLogger.Lines.Count > lines, "The first movement's line");
        for (var quiet = 0; quiet < QuietReadings; quiet++)
            await ReadAsync(Motion(felt: false));
        await ReadAsync(Motion(felt: true));
        await UntilAsync(() => _rig.SamplerLogger.Lines.Count > lines + 1, "The second movement's line");
        await SettleAsync();

        var said = _rig.SamplerLogger.Lines.Skip(lines).Select(line => line.Text);
        Assert.Multiple(() =>
        {
            Assert.That(SituationNow(), Is.EqualTo(before));
            Assert.That(before.State, Is.EqualTo(state));
            Assert.That(before.Newest, Is.Not.Null);
            Assert.That(said, Is.EqualTo(new[] { SensedLine(state), SensedLine(state) }));
        });
    }

    /// <summary>Takes the camera from Watching to this state without its clock moving.</summary>
    private async Task ReachAsync(OperatingState state)
    {
        var visit = await _rig.WakeAsync();
        if (state is Alert)
            await BringAsync(visit, OutcomeKind.DangerConfirmed, Alert);
        if (state is Verification or Tracking or Interaction)
            await BringAsync(visit, OutcomeKind.Accepted, Verification);
        if (state is Tracking or Interaction)
            await BringAsync(visit, OutcomeKind.Confirmed, Tracking);
        if (state is not Interaction)
            return;

        var close = new Sighting(_rig.Clock.GetUtcNow(), [DevicePart.Radar]);
        _rig.Queue.Write(new ControlInput.Sensed(PresenceChange.InZone, _rig.States.Ticket, close));
        await _rig.UntilAsync(Interaction);
    }

    /// <summary>The board gives this event its outcome, which brings the camera to this state.</summary>
    private async Task BringAsync(DeviceEventId visit, OutcomeKind outcome, OperatingState state)
    {
        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, outcome));
        await _rig.UntilAsync(state);
    }

    /// <summary>Lets one sample period pass, in which the sensors read this, and waits for that reading.</summary>
    private async Task ReadAsync(PresenceReading reading)
    {
        _rig.Presence.Sense(reading);
        var read = _rig.Presence.Reads.Reached;
        _rig.Clock.Advance(TimeSpan.FromMilliseconds(500));

        // It yields instead of sleeping, since three minutes are hundreds of readings.
        var waited = Stopwatch.StartNew();
        while (_rig.Presence.Reads.Reached == read)
        {
            Assert.That(waited.Elapsed, Is.LessThan(Patience), "The next reading never came.");
            await Task.Yield();
        }
    }

    /// <summary>
    /// Waits until the controller has taken everything queued so far: it says on its log that it drops this input, and
    /// it takes them in order.
    /// </summary>
    private async Task SettleAsync()
    {
        var dropped = DroppedInputs();
        _rig.Queue.Write(new ControlInput.Made(StateInput.PartsReady(afterFirstCheck: true), _over));
        await UntilAsync(() => DroppedInputs() > dropped, "The controller's word on the late input");
    }

    /// <summary>How many inputs from a state already over the controller has dropped.</summary>
    private int DroppedInputs() => _rig.Logger.Lines.Count(line => line.Text.Contains(Dropped));

    /// <summary>Where the camera stands now.</summary>
    private Situation SituationNow()
    {
        var state = _rig.States.Current;
        return new Situation(state, _rig.Ledger.Driving, _rig.LastWaking.In(state)?.EventId);
    }

    /// <summary>The line of somebody the motion sensor felt in this state, with the radar out.</summary>
    private static string SensedLine(OperatingState state)
    {
        var radar = HalfEvidence.NotCounted.Wire();
        var motion = HalfEvidence.Seen.Wire();
        var sensed = new PresenceChangedHoles(PresenceChange.Sensed.Wire(), state, radar, motion);
        return MessageText.Format(ControllerMessage.PresenceChanged, sensed);
    }

    /// <summary>The motion sensor feels somebody or not, and the radar sees nobody.</summary>
    private static PresenceReading Motion(bool felt) => new(new RadarReading(false, 0), new HeatReading(felt));

    /// <summary>The camera's state, the event that drives it, if one does, and the newest event it opened.</summary>
    private sealed record Situation(OperatingState State, DeviceEventId? Driving, DeviceEventId? Newest);
}
