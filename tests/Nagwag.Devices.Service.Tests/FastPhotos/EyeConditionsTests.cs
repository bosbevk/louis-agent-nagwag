using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera.Watching;
using Nagwag.Devices.Service.FastPhotos;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Pace;

namespace Nagwag.Devices.Service.Tests.FastPhotos;

/// <summary>How warm a watch takes its camera to be: never cooler than whoever knows it says.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class EyeConditionsTests
{
    /// <summary>A driver's own word is taken as it is, and no word is never taken for a cool camera.</summary>
    [Test]
    public async Task ADriversWord_IsTaken_AndNoWordIsNoCoolCamera()
    {
        var warmth = new ShownWarmth(WarmthStage.Stopped);

        var stopped = (await ReadAsync(warmth, new PretendCamera())).Heat;
        warmth.BeforeAnswering = () => throw new InvalidOperationException();
        var unknown = (await ReadAsync(warmth, new PretendCamera())).Heat;

        Assert.That(stopped?.Stage, Is.EqualTo(WarmthStage.Stopped));
        Assert.That(unknown, Is.Null);
    }

    /// <summary>A camera with no thermometer that its health says is too warm is one that is stopped.</summary>
    [Test]
    public async Task WithNoThermometer_TheHealthSaysItIsTooWarm()
    {
        var camera = new PretendCamera();
        camera.Answer(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.Overheated));

        var heat = (await ReadAsync(null, camera)).Heat;

        Assert.That((heat?.Stage, heat?.Reason), Is.EqualTo((WarmthStage.Stopped, PartReason.Overheated)));
    }

    /// <summary>What comes before a watch now, in Detection, once the camera's health was asked.</summary>
    private static async Task<WatchConditions> ReadAsync(IReportsWarmth? warmth, PretendCamera camera)
    {
        using var states = new CameraStates(TimeProvider.System);
        var register = new HealthRegister(DeviceProfile.Camera,
            [new HealthRegister.Source(camera, ICamera.Parts)], NullLogger<HealthRegister>.Instance);
        await register.RefreshAsync(CancellationToken.None);
        return new EyeConditions(warmth, register, states, CallPermissions.Camera).ReadIn(OperatingState.Detection);
    }
}
