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
using Nagwag.Devices.Service.Tests.Clocks;
using Nagwag.Devices.Service.Tests.Control.Events.InFault;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Repeats;

/// <summary>
/// A second visit in the same state is said again. In a state that already looks at somebody, or stands in its alert,
/// it is an event that waits: the state stays, and so does the event that drives it. Nor does a clock set back between
/// two visitors leave the second without an event.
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
    /// With the radar out, the motion sensor feels somebody twice, three minutes apart. Both are said, the camera stays
    /// in its state on the event that drives it, and the second movement alone opens an event, which waits.
    /// </summary>
    [TestCase(Detection)]
    [TestCase(Verification)]
    [TestCase(Tracking)]
    [TestCase(Interaction)]
    [TestCase(Alert)]
    public async Task ASecondSomebody_IsAnEventThatWaits_AndTheStateStays(OperatingState state)
    {
        await ReachAsync(state);
        _rig.Register.MarkDown(DevicePart.Radar, PartReason.NoResponse);
        await _rig.SettleAsync();
        var before = SituationNow();
        var opened = OpenedEvents.LinesIn(_rig.LedgerLogger).Count;
        var lines = _rig.SamplerLogger.Lines.Count;

        await _rig.ReadOnceAsync(Motion(felt: true));
        await UntilAsync(() => _rig.SamplerLogger.Lines.Count > lines, "The first movement's line");
        await _rig.SettleAsync();
        var openedByTheFirst = OpenedEvents.LinesIn(_rig.LedgerLogger).Count - opened;
        await _rig.ReadForAsync(Motion(felt: false), Quiet);
        await _rig.ReadOnceAsync(Motion(felt: true));
        await UntilAsync(() => _rig.SamplerLogger.Lines.Count > lines + 1, "The second movement's line");
        await _rig.SettleAsync();

        var said = _rig.SamplerLogger.Lines.Skip(lines).Select(line => line.Text);
        Assert.Multiple(() =>
        {
            Assert.That(openedByTheFirst, Is.Zero, "The first movement is the visit the camera is busy with.");
            AssertOneMoreWaits(opened, before, state);
            Assert.That(said, Is.EqualTo(new[] { FeltLine(state), FeltLine(state) }));
        });
    }

    /// <summary>
    /// With both sensors well, somebody passes twice, a minute apart. Both visits are said to be sensed and gone, left
    /// is said once, the camera stays in its state on the event that drives it, and the second visit is one that waits.
    /// </summary>
    [TestCase(Verification)]
    [TestCase(Alert)]
    public async Task TwoVisitsAMinuteApart_AreSensedAndGoneTwice_AndTheSecondWaits(OperatingState state)
    {
        await ReachAsync(state);
        var before = SituationNow();
        var opened = OpenedEvents.LinesIn(_rig.LedgerLogger).Count;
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
            AssertOneMoreWaits(opened, before, state);
            Assert.That(said, Is.EqualTo(saidInTurn.Select(change => RadarLine(change, state))));
        });
    }

    /// <summary>
    /// Somebody is in view, leaves, the clock is set back 0.9 seconds after nine and a half quiet seconds, and somebody
    /// new comes: the quiet so far still counts, so gone has been said by then, the camera is in Recovery and the new
    /// visitor wakes it with their own event.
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
        var beforeTheNext = _rig.States.Current;
        var lines = _rig.SamplerLogger.Lines.Count;
        await _rig.ReadOnceAsync(Radar(4));
        await UntilAsync(() => _rig.SamplerLogger.Lines.Count > lines, "The new visitor's line");
        await _rig.SettleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(beforeTheNext, Is.EqualTo(Recovery), "Gone was said before the next one came.");
            Assert.That(OpenedEvents.LinesIn(_rig.LedgerLogger), Has.Count.EqualTo(2));
        });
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

    /// <summary>
    /// Exactly one event was opened beyond these, the newest, and it waits, while the camera stands where it stood.
    /// </summary>
    private void AssertOneMoreWaits(int opened, Situation before, OperatingState state)
    {
        var added = OpenedEvents.LinesIn(_rig.LedgerLogger).Skip(opened).Select(OpenedEvents.IdIn).ToList();
        var newest = _rig.NewestEvent.In(_rig.States.Current);
        Assert.That(before.Ticket.State, Is.EqualTo(state));
        Assert.That(SituationNow(), Is.EqualTo(before));
        Assert.That(added, Has.Count.EqualTo(1));
        Assert.That(added, Has.All.EqualTo(newest?.EventId), "It is the newest.");
        Assert.That(newest?.IsDriving, Is.False, "It waits.");
    }

    /// <summary>Where the camera stands now.</summary>
    private Situation SituationNow() => new(_rig.States.Ticket, _rig.Ledger.Driving);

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

    /// <summary>The camera's state, which one of all it was in, and the event that drives it, if one does.</summary>
    private sealed record Situation(StateTicket Ticket, DeviceEventId? Driving);
}
