using LouisAgent.Choices;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Tests.Control;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Health.Noticed;

/// <summary>
/// What the health page tells of the newest event while the controller lives through walks, waits and late readings:
/// which sensors, at what time, under which id, and whether it drives the Eye.
/// </summary>
public sealed class WalksOnThePageTests
{
    /// <summary>What a reading made in a state already over leaves on the controller's log.</summary>
    private const string Dropped = "was made in the camera's state";

    /// <summary>When the rig's clock stands at its first sample: half a second past nine at night.</summary>
    private const string FirstSample = "2026-12-07T21:00:00.5Z";

    private ControllerRig _rig = null!;
    private HealthPage _page = null!;

    /// <summary>A test's own controller, with its health served.</summary>
    [SetUp]
    public async Task SetUp()
    {
        _rig = new ControllerRig();
        _page = await HealthPage.ServedAsync(_rig);
    }

    /// <summary>Closes the page, then stops the controller.</summary>
    [TearDown]
    public async Task TearDown()
    {
        await _page.DisposeAsync();
        await _rig.DisposeAsync();
    }

    /// <summary>Each sensor is named when it notices something and never when it doesn't, the radar first.</summary>
    [TestCase(true, false, "radar", TestName = "EachSensor_IsNamedByItself(the radar)")]
    [TestCase(false, true, "heat_sensor", TestName = "EachSensor_IsNamedByItself(the motion sensor)")]
    [TestCase(true, true, "radar, heat_sensor", TestName = "EachSensor_IsNamedByItself(both)")]
    public async Task EachSensor_IsNamedByItself(bool byRadar, bool byMotion, string named)
    {
        await _rig.StartWatchingAsync();

        _rig.Presence.Sense(Noticed(byRadar, byMotion));
        await _rig.PassTimeAsync(TimeSpan.FromMilliseconds(500));
        var newest = await _page.UntilAnotherAsync(before: null);

        Assert.That(newest?.NoticedBy, Is.EqualTo(named));
    }

    /// <summary>
    /// A radar that is down is never named, though it still says it sees something: only the sensor that counts is.
    /// </summary>
    [Test]
    public async Task ASensorThatIsDown_IsNeverNamed()
    {
        await _rig.StartWatchingAsync();
        _rig.Register.MarkDown(DevicePart.Radar, PartReason.NoResponse);

        _rig.Presence.Sense(Noticed(byRadar: true, byMotion: true));
        await _rig.PassTimeAsync(TimeSpan.FromMilliseconds(500));
        var newest = await _page.UntilAnotherAsync(before: null);

        Assert.That(newest?.NoticedBy, Is.EqualTo("heat_sensor"));
    }

    /// <summary>
    /// The event stays on the page after the visit and through the quiet, with its id, its time and its sensor. It
    /// drives the Eye in Detection alone, and no longer in Recovery and Watching, though nobody finished it.
    /// </summary>
    [Test]
    public async Task TheEvent_StaysReadable_AfterTheEyeWatchesAgain()
    {
        await _rig.StartWatchingAsync();
        _rig.Presence.Sense(Radar(4));
        await _rig.PassTimeAsync(TimeSpan.FromMilliseconds(500));
        var inDetection = await _page.UntilAnotherAsync(before: null);

        await _rig.SenseUntilAsync(Nobody(), Recovery);
        var inRecovery = await _page.ReadEventAsync();
        await _rig.PassTimeUntilAsync(Watching, TimeSpan.FromSeconds(60));
        var watchingAgain = await _page.ReadEventAsync();

        Assert.Multiple(() =>
        {
            Assert.That(inDetection, Is.EqualTo(
                new PageEvent(inDetection?.EventId, FirstSample, "radar", IsDriving: true)));
            Assert.That(inRecovery, Is.EqualTo(inDetection! with { IsDriving = false }));
            Assert.That(watchingAgain, Is.EqualTo(inDetection with { IsDriving = false }));
        });
    }

    /// <summary>
    /// Somebody back before the thirty quiet seconds are over is a new event, with an id and a time of its own.
    /// </summary>
    [Test]
    public async Task SomebodyBackWithin30Seconds_IsANewEvent()
    {
        await _rig.StartWatchingAsync();
        await _rig.SenseUntilAsync(Radar(4), Detection);
        var first = await _page.UntilAnotherAsync(before: null);

        await _rig.SenseUntilAsync(Nobody(), Recovery);
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(5));
        await _rig.SenseUntilAsync(Radar(4), Detection);
        var second = await _page.UntilAnotherAsync(first);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.Not.Null);
            Assert.That(second?.EventId, Is.Not.EqualTo(first?.EventId));
            Assert.That(second?.NoticedAtUtc, Is.Not.EqualTo(first?.NoticedAtUtc));
        });
    }

    /// <summary>Ten minutes in view, a reading every half second, is still the one event it began as.</summary>
    [Test]
    public async Task StandingInView_IsOneEvent()
    {
        await _rig.StartWatchingAsync();
        await _rig.SenseUntilAsync(Radar(4), Detection);
        var atFirst = await _page.UntilAnotherAsync(before: null);

        // Each half second is a reading of its own: the clock waits for one to reach the sensors before it goes on.
        for (var half = 0; half < 1200; half++)
        {
            await UntilTimersRanAsync(_rig.Clock);
            var read = _rig.Presence.Reads.Reached;
            _rig.Clock.Advance(TimeSpan.FromMilliseconds(500));
            while (_rig.Presence.Reads.Reached == read)
                await Task.Yield();
        }

        var tenMinutesOn = await _page.ReadEventAsync();
        Assert.Multiple(() =>
        {
            Assert.That(atFirst, Is.Not.Null);
            Assert.That(tenMinutesOn, Is.EqualTo(atFirst));
        });
    }

    /// <summary>
    /// An event the board accepts only once the camera watches again drives it then, and it is still the same event:
    /// its id, the time it was noticed and the sensor that did.
    /// </summary>
    [Test]
    public async Task AnEarlierEvent_TakenUpAgain_KeepsItsOwnIdTimeAndSensor()
    {
        await _rig.StartWatchingAsync();
        var visit = await _rig.WakeAsync(Noticed(byRadar: false, byMotion: true));
        var noticed = await _page.UntilAnotherAsync(before: null);
        await _rig.SenseUntilAsync(Nobody(), Recovery);
        await _rig.PassTimeUntilAsync(Watching, TimeSpan.FromSeconds(60));

        await _rig.AcceptAsync(visit);
        var takenUp = await _page.UntilAsync(newest => newest is { IsDriving: true });

        Assert.Multiple(() =>
        {
            Assert.That(noticed?.EventId, Is.EqualTo(visit.ToString()));
            Assert.That(takenUp, Is.EqualTo(noticed));
        });
    }

    /// <summary>
    /// The time is the reading's own, in UTC with a Z, though the controller only gets to it three seconds later.
    /// </summary>
    [Test]
    public async Task TheTime_IsWhenTheSensorSaidIt()
    {
        // Boot's lease holds the controller as it leaves Boot: the camera already watches and its sensors are read, but
        // nothing they say is taken yet.
        using var gate = new ManualResetEventSlim();
        await using var hold = _rig.States.Ticket.Lease.Register(() => gate.Wait(TimeSpan.FromSeconds(30)));
        await _rig.StartWatchingAsync();

        _rig.Presence.Sense(Radar(4));
        await _rig.PassTimeAsync(TimeSpan.FromMilliseconds(500));
        await ControllerRig.UntilAsync(IsSensed, "The radar's word");
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(3));
        var whileHeld = await _page.ReadEventAsync();
        gate.Set();
        var newest = await _page.UntilAnotherAsync(before: null);

        Assert.Multiple(() =>
        {
            Assert.That(whileHeld, Is.Null, "The controller was held, so it took nothing yet.");
            Assert.That(newest?.NoticedAtUtc, Is.EqualTo(FirstSample));
        });
    }

    /// <summary>
    /// A reading made in a state that is already over changes nothing on the page and opens no event, once the
    /// controller has taken it.
    /// </summary>
    [Test]
    public async Task ASightingFromAStateAlreadyOver_ChangesNothing()
    {
        await _rig.StartWatchingAsync();
        var over = _rig.States.Ticket;
        var visit = await _rig.VerifyAsync();
        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.NotConfirmed));
        await _rig.UntilAsync(Recovery);
        var before = await _page.ReadEventAsync();
        var lines = _rig.LedgerLogger.Lines.Count;

        var late = new Sighting(_rig.Clock.GetUtcNow(), [DevicePart.HeatSensor], Visit: 2);
        _rig.Queue.Write(new ControlInput.Sensed(PresenceChange.Sensed, over, late));
        await ControllerRig.UntilAsync(() => _rig.Logger.Lines.Any(line => line.Text.Contains(Dropped)) ||
            _rig.States.Current == Detection, "The controller's word on the late reading");

        var after = await _page.ReadEventAsync();
        Assert.Multiple(() =>
        {
            Assert.That(before?.EventId, Is.EqualTo(visit.ToString()));
            Assert.That(after, Is.EqualTo(before));
            Assert.That(_rig.LedgerLogger.Lines, Has.Count.EqualTo(lines));
            Assert.That(_rig.States.Current, Is.EqualTo(Recovery));
        });
    }

    /// <summary>
    /// The state turns before the ledger lets a visit go. A page read in between tells of the new state and says no,
    /// never that the event still drives the Eye.
    /// </summary>
    [Test]
    public async Task ThePage_NeverSaysYes_OnceTheStateHasMovedOn()
    {
        await _rig.StartWatchingAsync();
        var visit = await _rig.VerifyAsync();
        // Verification's lease holds the controller inside its change to Recovery. The hold is let go before the gate,
        // since letting it go waits for a callback still running.
        using var gate = new ManualResetEventSlim();
        await using var hold = _rig.States.Ticket.Lease.Register(() => gate.Wait(TimeSpan.FromSeconds(30)));

        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.NotConfirmed));
        await _rig.UntilAsync(Recovery);
        var page = await _page.ReadAsync();
        var stillDriving = _rig.Ledger.Driving;
        gate.Set();

        var newest = PageEvent.ReadFrom(page);
        Assert.Multiple(() =>
        {
            Assert.That(stillDriving, Is.EqualTo(visit), "The ledger hasn't heard of the change yet.");
            Assert.That(page.GetProperty("state").GetString(), Is.EqualTo(Recovery.Wire()));
            Assert.That(newest?.EventId, Is.EqualTo(visit.ToString()));
            Assert.That(newest?.IsDriving, Is.False);
        });
    }

    /// <summary>Whether the sampler has said that something was sensed.</summary>
    private bool IsSensed() => _rig.SamplerLogger.Lines.Any(line => line.Text.Contains(PresenceChange.Sensed.Wire()));

    /// <summary>A reading in which the radar, the motion sensor, or both notice something.</summary>
    private static PresenceReading Noticed(bool byRadar, bool byMotion) =>
        new(new RadarReading(byRadar, byRadar ? 4 : 0), new HeatReading(byMotion));
}
