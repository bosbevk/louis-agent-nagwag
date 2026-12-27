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
using Nagwag.Devices.Service.Tests.Clocks;
using Nagwag.Devices.Service.Tests.Control.Events.InFault;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Repeats;

/// <summary>
/// A second visit in the same state is said again, and in a state that already looks at somebody, or stands in its
/// alert, it changes nothing: not the state, not the event that drives it and not the newest event. Nor does a clock
/// set back between two visitors leave the second without an event.
/// </summary>
public sealed class SecondSightingTests
{
    /// <summary>The quiet between two movements three minutes apart, a reading every half second.</summary>
    private static readonly TimeSpan Quiet = TimeSpan.FromSeconds(179.5);

    private SteppedClock _clock = null!;
    private ControllerRig _rig = null!;

    /// <summary>A camera that watches, on a clock whose time of day can jump.</summary>
    [SetUp]
    public async Task SetUp()
    {
        _clock = new SteppedClock();
        _rig = new ControllerRig(_clock);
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
        await _rig.SettleAsync();
        var before = SituationNow();
        var lines = _rig.SamplerLogger.Lines.Count;

        await _rig.ReadOnceAsync(Motion(felt: true));
        await UntilAsync(() => _rig.SamplerLogger.Lines.Count > lines, "The first movement's line");
        await _rig.ReadForAsync(Motion(felt: false), Quiet);
        await _rig.ReadOnceAsync(Motion(felt: true));
        await UntilAsync(() => _rig.SamplerLogger.Lines.Count > lines + 1, "The second movement's line");
        await _rig.SettleAsync();

        var said = _rig.SamplerLogger.Lines.Skip(lines).Select(line => line.Text);
        Assert.Multiple(() =>
        {
            Assert.That(SituationNow(), Is.EqualTo(before));
            Assert.That(before.State, Is.EqualTo(state));
            Assert.That(before.Newest, Is.Not.Null);
            Assert.That(said, Is.EqualTo(new[] { FeltLine(state), FeltLine(state) }));
        });
    }

    /// <summary>
    /// With both sensors well, somebody passes twice, a minute apart. Both visits are said to be sensed and gone, left
    /// is said once, and the camera stays in its state on the events it had.
    /// </summary>
    [TestCase(Verification)]
    [TestCase(Alert)]
    public async Task TwoVisitsAMinuteApart_AreSensedAndGoneTwice_AndChangeNothing(OperatingState state)
    {
        await ReachAsync(state);
        var before = SituationNow();
        var lines = _rig.SamplerLogger.Lines.Count;
        PresenceChange[] saidInTurn =
        [
            PresenceChange.Sensed, PresenceChange.Left, PresenceChange.Gone, PresenceChange.Sensed, PresenceChange.Gone
        ];

        // Each stands there for two seconds, so left, due ten quiet seconds into the state, is due well before the
        // first gone, and a reading stamped a period late can't bring the two together.
        for (var visit = 0; visit < 2; visit++)
        {
            await _rig.ReadForAsync(Radar(4), TimeSpan.FromSeconds(2));
            await _rig.ReadForAsync(Nobody(), TimeSpan.FromSeconds(58));
        }

        await UntilAsync(() => _rig.SamplerLogger.Lines.Count >= lines + saidInTurn.Length, "The second gone's line");
        await _rig.SettleAsync();

        var said = _rig.SamplerLogger.Lines.Skip(lines).Select(line => line.Text);
        Assert.Multiple(() =>
        {
            Assert.That(SituationNow(), Is.EqualTo(before));
            Assert.That(before.State, Is.EqualTo(state));
            Assert.That(before.Newest, Is.Not.Null);
            Assert.That(said, Is.EqualTo(saidInTurn.Select(change => RadarLine(change, state))));
        });
    }

    /// <summary>
    /// Somebody is in view, leaves, the clock is set back 0.9 seconds after nine and a half quiet seconds, and somebody
    /// new comes: the quiet so far still counts, so gone has been said by then and the new visitor has their own event.
    /// </summary>
    [Test]
    public async Task AVisitorAfterAClockSetBack_HasAnEventOfTheirOwn()
    {
        await _rig.ReadOnceAsync(Radar(4));
        await _rig.UntilAsync(Detection);
        await _rig.ReadForAsync(Radar(4), TimeSpan.FromSeconds(1.5));
        await _rig.ReadForAsync(Nobody(), TimeSpan.FromSeconds(9.5));

        // The set-back lands between two readings, each stamped before the clock moves on: stamped late, the reading
        // after it wouldn't look earlier than the one before.
        await LetTheReadingBeStampedAsync();
        _clock.Jump(TimeSpan.FromSeconds(-0.9));
        await _rig.ReadOnceAsync(Nobody());
        await LetTheReadingBeStampedAsync();

        await _rig.ReadForAsync(Nobody(), TimeSpan.FromSeconds(3.5));
        await _rig.SettleAsync();
        var lines = _rig.SamplerLogger.Lines.Count;
        await _rig.ReadOnceAsync(Radar(4));
        await UntilAsync(() => _rig.SamplerLogger.Lines.Count > lines, "The new visitor's line");
        await _rig.SettleAsync();

        Assert.That(OpenedEvents.LinesIn(_rig.LedgerLogger), Has.Count.EqualTo(2));
    }

    /// <summary>
    /// Gives the sampler a moment of real time to stamp the reading it took, since a reading of nobody gives no sign
    /// of that.
    /// </summary>
    private static Task LetTheReadingBeStampedAsync() =>
        Task.Delay(TimeSpan.FromMilliseconds(100), CancellationToken.None);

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

        var close = new Sighting(_rig.Clock.GetUtcNow(), [DevicePart.Radar], Visit: 1);
        _rig.Queue.Write(new ControlInput.Sensed(PresenceChange.InZone, _rig.States.Ticket, close));
        await _rig.UntilAsync(Interaction);
    }

    /// <summary>The board gives this event its outcome, which brings the camera to this state.</summary>
    private async Task BringAsync(DeviceEventId visit, OutcomeKind outcome, OperatingState state)
    {
        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, outcome));
        await _rig.UntilAsync(state);
    }

    /// <summary>Where the camera stands now.</summary>
    private Situation SituationNow()
    {
        var state = _rig.States.Current;
        return new Situation(state, _rig.Ledger.Driving, _rig.NewestEvent.In(state)?.EventId);
    }

    /// <summary>The line of somebody the motion sensor felt in this state, with the radar out.</summary>
    private static string FeltLine(OperatingState state) =>
        LineOf(PresenceChange.Sensed, state, HalfEvidence.NotCounted, HalfEvidence.Seen);

    /// <summary>The line of this change in this state, both sensors well and only the radar seeing somebody.</summary>
    private static string RadarLine(PresenceChange change, OperatingState state)
    {
        var radar = change is PresenceChange.Sensed ? HalfEvidence.Seen : HalfEvidence.NotSeen;
        return LineOf(change, state, radar, HalfEvidence.NotSeen);
    }

    /// <summary>The log's line of this change in this state, with what each sensor said.</summary>
    private static string LineOf(
        PresenceChange change, OperatingState state, HalfEvidence radar, HalfEvidence motion)
    {
        var changed = new PresenceChangedHoles(change.Wire(), state, radar.Wire(), motion.Wire());
        return MessageText.Format(ControllerMessage.PresenceChanged, changed);
    }

    /// <summary>The motion sensor feels somebody or not, and the radar sees nobody.</summary>
    private static PresenceReading Motion(bool felt) => new(new RadarReading(false, 0), new HeatReading(felt));

    /// <summary>The camera's state, the event that drives it, if one does, and the newest event it opened.</summary>
    private sealed record Situation(OperatingState State, DeviceEventId? Driving, DeviceEventId? Newest);
}
