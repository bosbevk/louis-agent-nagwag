using Nagwag.Devices.Contract.Health;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Control.Presence.SensorOut;

/// <summary>
/// With the motion sensor out and the radar well, the radar alone says that somebody is gone, so each visit ends and
/// the camera watches again before the next.
/// </summary>
public sealed class HeatSensorOutVisitTests
{
    private SensorOutDrive _eye = null!;

    /// <summary>A controller that hasn't started, its sensors well.</summary>
    [SetUp]
    public void SetUp() => _eye = new SensorOutDrive();

    /// <summary>Stops the controller and lets its parts go.</summary>
    [TearDown]
    public async Task TearDown() => await _eye.DisposeAsync();

    /// <summary>The motion sensor is out from the start: two visits are an event each.</summary>
    [Test]
    public async Task HeatSensorOutFromTheStart_TwoVisits_AreAnEventEach()
    {
        await _eye.BreakAsync(DevicePart.HeatSensor);
        await _eye.Rig.StartWatchingAsync();

        await _eye.PassByAsync(1);
        _eye.AssertOpened(1, Watching);
        await _eye.PassByAsync(1);
        _eye.AssertOpened(2, Watching);
    }

    /// <summary>The motion sensor breaks with somebody in view: that visit and the next are an event each.</summary>
    [Test]
    public async Task HeatSensorBrokenInDetection_ThatVisitAndTheNext_AreAnEventEach()
    {
        await _eye.Rig.StartWatchingAsync();
        await _eye.ComeAsync();
        _eye.AssertOpened(1, Detection);
        await _eye.BreakAsync(DevicePart.HeatSensor);

        await _eye.LeaveAsync();
        _eye.AssertOpened(1, Watching);
        await _eye.PassByAsync(1);
        _eye.AssertOpened(2, Watching);
    }
}
