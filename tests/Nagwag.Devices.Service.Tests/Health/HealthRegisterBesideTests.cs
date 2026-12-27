using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Health;

/// <summary>
/// A fault that says a second reason beside its first leaves both in the device's health, however the register hears
/// of it.
/// </summary>
public class HealthRegisterBesideTests
{
    /// <summary>The camera's two parts, which its driver answers for.</summary>
    private static readonly DevicePart[] CameraParts = [DevicePart.CameraModule, DevicePart.HeadPosition];

    private FailingHealthDriver _camera = null!;
    private HealthRegister _register = null!;

    /// <summary>A register for a camera whose drivers all answer ok, its camera's driver the test's.</summary>
    [SetUp]
    public void SetUp()
    {
        _camera = new FailingHealthDriver(CameraParts);
        DevicePart[] others = [DevicePart.FrameStore, DevicePart.Radar, DevicePart.HeatSensor, DevicePart.Speaker];
        HealthRegister.Source[] sources =
        [
            new(_camera, CameraParts),
            new(new FailingHealthDriver(others), others)
        ];
        _register = new HealthRegister(DeviceProfile.Camera, sources, NullLogger<HealthRegister>.Instance);
    }

    /// <summary>
    /// A locked-out head that is lost too is reported so, by a call that failed with both and by a health check that
    /// throws both.
    /// </summary>
    [Test]
    public async Task AFaultWithASecondReason_IsReportedWithBoth([Values] bool byAHealthCheck)
    {
        await _register.RefreshAsync(CancellationToken.None);
        var failed = new PartFailedException(DevicePart.HeadPosition, PartReason.ProtectionLockout,
            beside: PartReason.PositionLost);

        if (byAHealthCheck)
        {
            _camera.FailWith(failed);
            await _register.RefreshAsync(CancellationToken.None);
        }
        else
        {
            _register.MarkDown(CameraParts, failed);
        }

        var reported = _register
            .Report(OperatingState.Fault, [], SwitchState.Off, newestEvent: null, PiWarmth.Unread).Parts;
        var both = new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.ProtectionLockout,
            PartReason.PositionLost);
        Assert.That(reported.Single(health => health.Part is DevicePart.HeadPosition), Is.EqualTo(both));
    }
}
