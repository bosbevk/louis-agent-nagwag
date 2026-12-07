using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Health;
using Nagwag.Devices.Service.Messages.Health.Holes;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Health;

/// <summary>
/// A driver's health check that throws a part's fault speaks only for that part, and only when the part is its own:
/// a fault named for another driver's part changes no part and sees none of its own.
/// </summary>
public class HealthCheckFaultTests
{
    /// <summary>The camera's two parts, which its driver answers for.</summary>
    private static readonly DevicePart[] CameraParts = [DevicePart.CameraModule, DevicePart.HeadPosition];

    private FailingHealthDriver _camera = null!;
    private RecordingLogger<HealthRegister> _log = null!;
    private HealthRegister _register = null!;

    /// <summary>
    /// A register for a camera whose drivers all answer ok, its camera driver the test's, and its log kept.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        _camera = new FailingHealthDriver(CameraParts);
        _log = new RecordingLogger<HealthRegister>();
        _register = new HealthRegister(DeviceProfile.Camera,
        [
            new HealthRegister.Source(_camera, CameraParts),
            new HealthRegister.Source(new FailingHealthDriver(DevicePart.FrameStore), [DevicePart.FrameStore]),
            new HealthRegister.Source(new FailingHealthDriver(DevicePart.Radar, DevicePart.HeatSensor),
                [DevicePart.Radar, DevicePart.HeatSensor]),
            new HealthRegister.Source(new FailingHealthDriver(DevicePart.Speaker), [DevicePart.Speaker])
        ], _log);
    }

    /// <summary>
    /// A check that failed, then throws a fault for another driver's part, clears none of its own parts' unseen
    /// health check, and marks no part down, the other driver's included.
    /// </summary>
    [Test]
    public async Task AFaultForAnotherDriversPart_ClearsNoneOfItsUnseenParts()
    {
        await _register.RefreshAsync(CancellationToken.None);
        _camera.FailWith(new InvalidOperationException("unreachable"));
        await _register.RefreshAsync(CancellationToken.None);
        var before = _register.Parts;

        _camera.FailWith(new PartFailedException(DevicePart.Speaker, PartReason.NoResponse));
        await _register.RefreshAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(Unseen(), Is.EqualTo((string[])["HealthCheck: CameraModule, HeadPosition"]));
            Assert.That(_register.Parts, Is.EqualTo(before));
        });
    }

    /// <summary>
    /// A check that answered, then throws a fault for another driver's part, leaves its own parts unseen with their
    /// last health, and the fault is logged once, as they become unseen, however many checks it lasts.
    /// </summary>
    [Test]
    public async Task AFaultForAnotherDriversPart_LeavesItsPartsUnseen_AndIsLoggedOnce()
    {
        await _register.RefreshAsync(CancellationToken.None);
        var before = _register.Parts;

        _camera.FailWith(new PartFailedException(DevicePart.Speaker, PartReason.NoResponse));
        for (var check = 0; check < 3; check++)
            await _register.RefreshAsync(CancellationToken.None);

        var named = new FailedPartNotInCallHoles("speaker", "camera_module, head_position");
        Assert.Multiple(() =>
        {
            Assert.That(Unseen(), Is.EqualTo((string[])["HealthCheck: CameraModule, HeadPosition"]));
            Assert.That(_register.Parts, Is.EqualTo(before));
            Assert.That(_log.Lines,
                Is.EqualTo(new[] { (LogLevel.Warning, MessageText.Format(HealthMessage.FailedPartNotInCall, named)) }));
        });
    }

    /// <summary>Each way of watching that fails now, as its kind and its parts in words.</summary>
    private string[] Unseen() =>
    [
        .. _register.Report(OperatingState.Watching).Monitoring
            .Select(fault => $"{fault.Monitor}: {string.Join(", ", fault.Parts)}")
    ];
}
