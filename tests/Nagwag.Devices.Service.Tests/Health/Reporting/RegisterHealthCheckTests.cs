using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Reporting;

namespace Nagwag.Devices.Service.Tests.Health.Reporting;

/// <summary>
/// The health check tells the register's readiness as it stands, ready healthy, waiting degraded and lost unhealthy,
/// and reading it asks no driver and changes nothing.
/// </summary>
public class RegisterHealthCheckTests
{
    private CountingHealthDriver _driver = null!;
    private HealthRegister _register = null!;

    /// <summary>A camera's register, its every part answered ok by one counting driver.</summary>
    [SetUp]
    public void SetUp()
    {
        HashSet<DevicePart> given =
        [
            DevicePart.CameraModule, DevicePart.FrameStore, DevicePart.HeadPosition, DevicePart.Radar,
            DevicePart.HeatSensor, DevicePart.Speaker
        ];
        _driver = new CountingHealthDriver([.. given]);
        HealthRegister.Source source = new(_driver, [.. given]);
        _register = new HealthRegister(DeviceProfile.Camera, [source], NullLogger<HealthRegister>.Instance);
    }

    /// <summary>A register nothing has answered yet is waiting, which reads as degraded.</summary>
    [Test]
    public async Task Waiting_IsDegraded() =>
        Assert.That(await StatusAsync(), Is.EqualTo(HealthStatus.Degraded));

    /// <summary>A register every part answered ok is ready, which reads as healthy.</summary>
    [Test]
    public async Task Ready_IsHealthy()
    {
        await _register.RefreshAsync(CancellationToken.None);

        Assert.That(await StatusAsync(), Is.EqualTo(HealthStatus.Healthy));
    }

    /// <summary>A register that lost a part the camera needs is lost, which reads as unhealthy.</summary>
    [Test]
    public async Task Lost_IsUnhealthy()
    {
        await _register.RefreshAsync(CancellationToken.None);
        _register.MarkDown(DevicePart.Speaker, PartReason.HardwareFault);

        Assert.That(await StatusAsync(), Is.EqualTo(HealthStatus.Unhealthy));
    }

    /// <summary>Reading the check, again and again, asks no driver, and every part stays as it was.</summary>
    [Test]
    public async Task ReadingTheCheck_AsksNoDriver_AndChangesNothing()
    {
        await _register.RefreshAsync(CancellationToken.None);
        var before = _register.Parts;

        await StatusAsync();
        await StatusAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_driver.Asked, Is.EqualTo(1));
            Assert.That(_register.Parts, Is.EqualTo(before));
        });
    }

    /// <summary>What the check says of the register now.</summary>
    private async Task<HealthStatus> StatusAsync()
    {
        var check = new RegisterHealthCheck(_register);
        var result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);
        return result.Status;
    }
}
