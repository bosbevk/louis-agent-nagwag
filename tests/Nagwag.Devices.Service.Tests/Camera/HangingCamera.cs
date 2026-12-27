using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Service.Tests.Health.TimedOut;

namespace Nagwag.Devices.Service.Tests.Camera;

/// <summary>
/// A camera stuck on its port: while the test holds it, every call, an aim, a picture, a scene read, a health check,
/// its qualification and its stop, hangs deaf to its token; let go, each answers at once. It notices a cancelled
/// token all the same, so a test knows the cancellation reached it.
/// </summary>
internal sealed class HangingCamera : ICamera, IQualifies, IStops
{
    private readonly TaskCompletionSource _cancellationHeard = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The gate every call stops at, and how many calls reached it.</summary>
    public DriverHold Calls { get; } = new();

    /// <summary>Done once the token of any call that reached the camera was cancelled.</summary>
    public Task CancellationHeard => _cancellationHeard.Task;

    /// <summary>Where the head last stopped.</summary>
    public AimAngles Aim
    {
        get => Volatile.Read(ref field);
        private set => Volatile.Write(ref field, value);
    } = AimAngles.Home;

    /// <inheritdoc />
    public AimReach Reach { get; } = new(new AngleRange(-35, 35), new AngleRange(-35, 35));

    /// <inheritdoc />
    public PictureLimits Limits => PictureLimits.Provisional;

    /// <summary>No: it has no module to keep open.</summary>
    public bool MayKeepItsModuleOpen => false;

    /// <summary>Turns the head once the gate lets the aim through.</summary>
    public async Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken)
    {
        await PassAsync(cancellationToken);
        Aim = aim;
    }

    /// <summary>Takes a small picture once the gate lets it through.</summary>
    public async Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        await PassAsync(cancellationToken);
        return new CameraFrame([0xFF, 0xD8], DateTimeOffset.UnixEpoch, PictureReading.NotSaid);
    }

    /// <summary>Can't judge the scene, once the gate lets the read through.</summary>
    public async Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken)
    {
        await PassAsync(cancellationToken);
        return SceneLight.Unknown;
    }

    /// <summary>Answers both its parts ok, once the gate lets the check through.</summary>
    public async Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken)
    {
        await PassAsync(cancellationToken);
        return [.. ICamera.Parts.Select(PartHealth.Ok)];
    }

    /// <summary>Proves itself once the gate lets the qualification through.</summary>
    public Task QualifyAsync(CancellationToken cancellationToken) => PassAsync(cancellationToken);

    /// <summary>Stops once the gate lets the stop through.</summary>
    public Task StopAsync(CancellationToken cancellationToken) => PassAsync(cancellationToken);

    /// <summary>Passes the gate whatever the token says, noting only when the token is cancelled.</summary>
    private Task PassAsync(CancellationToken cancellationToken)
    {
        // Registered before the gate, which may block the thread, so a cancellation while held is still noticed.
        cancellationToken.Register(() => _cancellationHeard.TrySetResult());
        return Calls.PassAsync();
    }
}
