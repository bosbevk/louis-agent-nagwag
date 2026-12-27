using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Health.Saying;

/// <summary>
/// The device says it is ready only while a sensor that can notice somebody is ok and seen in every way it is watched,
/// and says it waits while none is. What the camera's controller hears goes by the parts' answers alone.
/// </summary>
public class SaidReadinessTests
{
    /// <summary>What a device that is ready says, in its report and to .NET's health checks.</summary>
    private static readonly Said Ready = new(Readiness.Ready, HealthStatus.Healthy);

    /// <summary>What a device that waits says, in its report and to .NET's health checks.</summary>
    private static readonly Said Waiting = new(Readiness.Waiting, HealthStatus.Degraded);

    /// <summary>What a device that lost something it needs says, in its report and to .NET's health checks.</summary>
    private static readonly Said Lost = new(Readiness.Lost, HealthStatus.Unhealthy);

    private FailingHealthDriver _sensors = null!;
    private HealthRegister _register = null!;

    /// <summary>
    /// A camera's register, its two sensors answered by one driver a test can fail and its other parts, the thermal
    /// sensor among them, by another. Every part has answered ok once.
    /// </summary>
    [SetUp]
    public async Task SetUp()
    {
        DevicePart[] others =
        [
            DevicePart.CameraModule, DevicePart.FrameStore, DevicePart.HeadPosition, DevicePart.Speaker,
            DevicePart.ThermalSensor
        ];
        _sensors = new FailingHealthDriver([.. IPresenceSensor.Parts]);
        HealthRegister.Source[] sources =
        [
            new(_sensors, IPresenceSensor.Parts),
            new(new FailingHealthDriver(others), others)
        ];
        _register = new HealthRegister(DeviceProfile.Camera, sources, NullLogger<HealthRegister>.Instance);
        await _register.RefreshAsync(CancellationToken.None);
    }

    /// <summary>
    /// With neither sensor seen, whichever way of watching fails, the device says it waits, and it says it is ready
    /// again as soon as they are seen.
    /// </summary>
    [Test]
    public async Task WithNeitherSensorSeen_TheDeviceWaits_UntilTheyAreSeenAgain([Values] MonitoringKind kind)
    {
        _register.MarkMonitoringFailed(kind, IPresenceSensor.Parts);
        var unseen = await SaidAsync();
        _register.ClearMonitoringFailed(kind, IPresenceSensor.Parts);
        var seenAgain = await SaidAsync();

        Assert.Multiple(() =>
        {
            Assert.That(unseen, Is.EqualTo(Waiting));
            Assert.That(seenAgain, Is.EqualTo(Ready));
        });
    }

    /// <summary>
    /// While the device says it waits because its sensors' check fails, the controller hears nothing, and a refresh
    /// answers ready with the revision it had.
    /// </summary>
    [Test]
    public async Task ASensorsCheckThatFails_IsSaid_AndTellsTheControllerNothing()
    {
        var heard = Listen();
        _sensors.FailWith(new InvalidOperationException("The sensors can't be asked."));

        var answered = await _register.RefreshAsync(CancellationToken.None);

        await AssertOnlySaidAsync(heard, answered);
    }

    /// <summary>The same while reading the sensors keeps failing, though their check answers ok.</summary>
    [Test]
    public async Task SamplingThatFails_IsSaid_AndTellsTheControllerNothing()
    {
        var heard = Listen();
        _register.MarkMonitoringFailed(MonitoringKind.PresenceSampling, IPresenceSensor.Parts);

        var answered = await _register.RefreshAsync(CancellationToken.None);

        await AssertOnlySaidAsync(heard, answered);
    }

    /// <summary>
    /// With one sensor down and the other unseen, no sensor's reading counts, so the device waits: one that is seen
    /// and another that is ok don't add up to one that counts.
    /// </summary>
    [TestCase(DevicePart.Radar, DevicePart.HeatSensor)]
    [TestCase(DevicePart.HeatSensor, DevicePart.Radar)]
    public async Task WithOneSensorDown_AndTheOtherUnseen_TheDeviceWaits(DevicePart down, DevicePart unseen)
    {
        _register.MarkDown(down, PartReason.NoResponse);
        _register.MarkMonitoringFailed(MonitoringKind.HealthCheck, [unseen]);

        Assert.That(await SaidAsync(), Is.EqualTo(Waiting));
    }

    /// <summary>One sensor that can't be seen costs nothing while the other can: that one still notices.</summary>
    [TestCase(DevicePart.Radar)]
    [TestCase(DevicePart.HeatSensor)]
    public async Task WithOneSensorUnseen_AndTheOtherFine_TheDeviceIsReady(DevicePart unseen)
    {
        _register.MarkMonitoringFailed(MonitoringKind.HealthCheck, [unseen]);

        Assert.That(await SaidAsync(), Is.EqualTo(Ready));
    }

    /// <summary>
    /// A part that notices nobody by itself, and can't be seen now, leaves the device ready: the camera goes on using
    /// it by its last health.
    /// </summary>
    [TestCase(DevicePart.CameraModule)]
    [TestCase(DevicePart.HeadPosition)]
    [TestCase(DevicePart.Speaker)]
    [TestCase(DevicePart.ThermalSensor)]
    public async Task AnyOtherPartUnseen_LeavesTheDeviceReady(DevicePart unseen)
    {
        _register.MarkMonitoringFailed(MonitoringKind.HealthCheck, [unseen]);

        Assert.That(await SaidAsync(), Is.EqualTo(Ready));
    }

    /// <summary>A device that lost a part it needs says so, and sensors that can't be seen never soften it.</summary>
    [Test]
    public async Task ARequiredPartDown_WithNeitherSensorSeen_IsStillLost()
    {
        _register.MarkDown(DevicePart.Speaker, PartReason.HardwareFault);
        _register.MarkMonitoringFailed(MonitoringKind.HealthCheck, IPresenceSensor.Parts);

        Assert.That(await SaidAsync(), Is.EqualTo(Lost));
    }

    /// <summary>
    /// The device says it waits, while the controller heard nothing and was answered ready, with the revision the
    /// first refresh left.
    /// </summary>
    private async Task AssertOnlySaidAsync(IReadOnlyList<HealthRegister.ReadinessReport> heard,
        HealthRegister.ReadinessReport answered)
    {
        var said = await SaidAsync();
        Assert.Multiple(() =>
        {
            Assert.That(heard, Is.Empty);
            Assert.That(answered, Is.EqualTo(new HealthRegister.ReadinessReport(Readiness.Ready, 1)));
            Assert.That(said, Is.EqualTo(Waiting));
        });
    }

    /// <summary>What the device says now, in its report and to .NET's health checks.</summary>
    private async Task<Said> SaidAsync()
    {
        var report = _register.Report(OperatingState.Watching, [], SwitchState.Off, newestEvent: null, PiWarmth.Unread);
        var check = new RegisterHealthCheck(_register);
        var result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);
        return new Said(report.Readiness, result.Status);
    }

    /// <summary>Every readiness the register announces from now on, as the controller hears it.</summary>
    private List<HealthRegister.ReadinessReport> Listen()
    {
        List<HealthRegister.ReadinessReport> heard = [];
        _register.ReadinessChanged += heard.Add;
        return heard;
    }

    /// <summary>What a device says of itself to the outside: in its own report, and to .NET's health checks.</summary>
    private sealed record Said(Readiness Reported, HealthStatus DotNet);
}
