using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence;

/// <summary>
/// The sampler reads only the halves of presence the register holds as ok. A half that is down is no evidence either
/// way: what it still says can't wake the camera or keep a visit going, while the other half, healthy, still can, and
/// what presence says never finishes an event or ends the alert.
/// </summary>
public class PresenceSamplerTests
{
    /// <summary>Why the radar is down in these tests: it stopped answering.</summary>
    private const PartReason RadarDown = PartReason.NoResponse;

    private ControllerRig _rig = null!;

    [SetUp]
    public void SetUp() => _rig = new ControllerRig();

    [TearDown]
    public async Task TearDown() => await _rig.DisposeAsync();

    /// <summary>
    /// A radar the register holds down, still saying someone is a metre away, wakes nothing: the camera keeps
    /// watching and opens no event.
    /// </summary>
    [Test]
    public async Task ARadarDown_SayingSomeoneIsClose_WakesNothing()
    {
        await _rig.StartWatchingAsync();
        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);

        _rig.Presence.Sense(Radar(1));
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(3));

        Assert.Multiple(() =>
        {
            Assert.That(_rig.States.Current, Is.EqualTo(Watching));
            Assert.That(_rig.Ledger.Driving, Is.Null);
        });
    }

    /// <summary>
    /// A visit the radar began ends once the heat sensor has felt nobody for the window, though the radar, now down,
    /// still says someone is there; and back in Watching after Recovery, its word opens no new event.
    /// </summary>
    [Test]
    public async Task ARadarDown_CannotHoldAVisit_NorWakeTheCameraAgain()
    {
        await _rig.StartWatchingAsync();
        await _rig.SenseUntilAsync(Radar(4), Detection);

        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);
        var gone = await _rig.PassTimeUntilAsync(Recovery, TimeSpan.FromSeconds(20));
        await _rig.PassTimeUntilAsync(Watching, TimeSpan.FromSeconds(60));
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(3));

        Assert.Multiple(() =>
        {
            Assert.That(gone, Is.InRange(TimeSpan.FromSeconds(9.5), TimeSpan.FromSeconds(11)));
            Assert.That(_rig.States.Current, Is.EqualTo(Watching));
            Assert.That(_rig.Ledger.Driving, Is.Null);
        });
    }

    /// <summary>With the radar down, a warm body the heat sensor still feels keeps the visit: nobody is gone.</summary>
    [Test]
    public async Task AWarmBodyStillFelt_KeepsTheVisit_WhileTheRadarIsDown()
    {
        await _rig.StartWatchingAsync();
        await _rig.SenseUntilAsync(Radar(4), Detection);

        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);
        _rig.Presence.Sense(Warmth());
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(15));

        Assert.That(_rig.States.Current, Is.EqualTo(Detection));
    }

    /// <summary>
    /// With the radar down, a heat sensor that feels nobody for the window lets the visitor leave the zone, though the
    /// radar still says they stand two metres away: Interaction ends in Recovery, and the event stays unfinished, for
    /// only the board finishes one.
    /// </summary>
    [Test]
    public async Task TheHeatSensorAlone_FeelingNobody_EndsInteraction_AfterTheWindow()
    {
        var visit = await ReachInteractionAsync();

        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);
        var left = await _rig.PassTimeUntilAsync(Recovery, TimeSpan.FromSeconds(20));

        Assert.Multiple(() =>
        {
            Assert.That(left, Is.InRange(TimeSpan.FromSeconds(9.5), TimeSpan.FromSeconds(11)));
            Assert.That(_rig.Ledger.Find(visit)!.IsFinished, Is.False);
        });
    }

    /// <summary>
    /// With the radar down, a warm body the heat sensor still feels keeps Interaction: warmth says nothing of the
    /// zone, so nobody has left it.
    /// </summary>
    [Test]
    public async Task AWarmBodyStillFelt_KeepsInteraction_WhileTheRadarIsDown()
    {
        await ReachInteractionAsync();

        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);
        _rig.Presence.Sense(Warmth());
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(15));

        Assert.That(_rig.States.Current, Is.EqualTo(Interaction));
    }

    /// <summary>Once the radar answers ok again, its word counts: someone it sees wakes the camera.</summary>
    [Test]
    public async Task ARadarBackOk_CountsAgain()
    {
        await _rig.StartWatchingAsync();
        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);
        _rig.Presence.Sense(Radar(4));
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(2));
        var whileDown = _rig.States.Current;

        await _rig.Register.RefreshAsync(CancellationToken.None);
        await _rig.PassTimeUntilAsync(Detection, TimeSpan.FromSeconds(3));

        Assert.That(whileDown, Is.EqualTo(Watching));
    }

    /// <summary>
    /// What presence says never finishes an event or ends the alert: in Alert, with the radar down and nobody felt for
    /// longer than the window, the alert keeps its danger and the event stays unfinished, until the board says.
    /// </summary>
    [Test]
    public async Task Presence_NeverFinishesAnEvent_NorEndsTheAlert()
    {
        await _rig.StartWatchingAsync();
        await _rig.SenseUntilAsync(Radar(4), Detection);
        var visit = _rig.Ledger.Driving!.Value;
        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.DangerConfirmed));
        await _rig.UntilAsync(Alert);

        _rig.Register.MarkDown(DevicePart.Radar, RadarDown);
        _rig.Presence.Sense(Nobody());
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(15));

        Assert.Multiple(() =>
        {
            Assert.That(_rig.States.Current, Is.EqualTo(Alert));
            Assert.That(_rig.Ledger.Causes.Holds(visit), Is.True);
            Assert.That(_rig.Ledger.Find(visit)!.IsFinished, Is.False);
        });
    }

    /// <summary>A visit the board accepted and confirmed, and its visitor close enough to speak to.</summary>
    private async Task<DeviceEventId> ReachInteractionAsync()
    {
        await _rig.StartWatchingAsync();
        await _rig.SenseUntilAsync(Radar(4), Detection);
        var visit = _rig.Ledger.Driving!.Value;

        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.Accepted));
        await _rig.UntilAsync(Verification);
        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.Confirmed));
        await _rig.UntilAsync(Tracking);
        await _rig.SenseUntilAsync(Radar(2), Interaction);
        return visit;
    }

    /// <summary>The heat sensor feels a body's warmth, and the radar sees nothing.</summary>
    private static PresenceReading Warmth() => new(new RadarReading(false, 0), new HeatReading(true));
}
