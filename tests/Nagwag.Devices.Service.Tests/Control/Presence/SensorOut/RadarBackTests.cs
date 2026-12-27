using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Control.Presence.SensorOut;

/// <summary>
/// The radar is out and the camera is held in Detection, and then a sensor comes back: the visits written down
/// meanwhile stay, the camera goes on from there, and coming back is nobody's visit.
/// </summary>
public sealed class RadarBackTests
{
    /// <summary>A quiet long enough to say somebody is gone, and too short for Recovery to end.</summary>
    private static readonly TimeSpan UntilGone = TimeSpan.FromSeconds(12);

    /// <summary>A quiet long enough for Recovery to end.</summary>
    private static readonly TimeSpan UntilClear = TimeSpan.FromSeconds(40);

    private SensorOutDrive _eye = null!;

    /// <summary>A camera that watches with its radar out.</summary>
    [SetUp]
    public async Task SetUp()
    {
        _eye = new SensorOutDrive();
        await _eye.BreakAsync(DevicePart.Radar);
        await _eye.Rig.StartWatchingAsync();
    }

    /// <summary>Stops the controller and lets its parts go.</summary>
    [TearDown]
    public async Task TearDown() => await _eye.DisposeAsync();

    /// <summary>
    /// The board accepts the second of two visits while the first holds the camera. Once the radar is back and sees
    /// nobody, the camera recovers, and then the second has its turn and is verified.
    /// </summary>
    [Test]
    public async Task TheSecondVisitAccepted_HasItsTurn_OnceTheRadarIsBack()
    {
        await _eye.PassByAsync(2);
        await _eye.SayAsync(_eye.Opened[1], OutcomeKind.Accepted, Detection);
        _eye.AssertOpened(2, Detection, drives: 0);

        await _eye.MendAsync(DevicePart.Radar);
        await _eye.QuietAsync(UntilGone);
        _eye.AssertOpened(2, Recovery);
        await _eye.QuietAsync(UntilClear);

        _eye.AssertOpened(2, Verification, drives: 1);
    }

    /// <summary>
    /// Two visits with the radar out are both written down, and once it is back the camera watches again, so one more
    /// visit is a third event, which drives.
    /// </summary>
    [Test]
    public async Task TwoVisitsMeanwhile_AndOneAfterTheRadarIsBack_AreThreeEvents()
    {
        await _eye.PassByAsync(2);
        await _eye.MendAsync(DevicePart.Radar);
        await _eye.QuietAsync(UntilGone);
        await _eye.QuietAsync(UntilClear);
        _eye.AssertOpened(2, Watching);

        await _eye.ComeAsync();

        _eye.AssertOpened(3, Detection, drives: 2);
    }

    /// <summary>
    /// The radar comes back while the second person is in view, and they stay for three minutes more, seen by both
    /// sensors: the radar's return makes no visit of its own.
    /// </summary>
    [Test]
    public async Task SomebodyInViewAsTheRadarComesBack_IsStillOneVisit()
    {
        await _eye.PassByAsync(1);
        await _eye.ComeAsync();

        await _eye.MendAsync(DevicePart.Radar);
        await _eye.StayAsync(TimeSpan.FromMinutes(3));

        _eye.AssertOpened(2, Detection, drives: 0);
    }

    /// <summary>
    /// With both sensors out the camera is in Fault and nobody can be noticed, though somebody passes. Once the motion
    /// sensor is back it watches again, and the next person is a new event.
    /// </summary>
    [Test]
    public async Task BothSensorsOut_IsAFaultWithNoEvent_AndTheNextPersonIsOne()
    {
        await _eye.PassByAsync(1);
        await _eye.BreakAsync(DevicePart.HeatSensor);
        await _eye.Rig.UntilAsync(Fault);
        await _eye.PassByAsync(1);
        _eye.AssertOpened(1, Fault);

        await _eye.MendAsync(DevicePart.HeatSensor);
        await _eye.Rig.UntilAsync(Watching);
        await _eye.ComeAsync();

        _eye.AssertOpened(2, Detection, drives: 1);
    }
}
