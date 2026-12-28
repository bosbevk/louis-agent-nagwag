using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Tests.Tools.Fakes;

/// <summary>
/// A camera whose every aim fails with a software error that leaves the head where it was, never a part's fault,
/// while its parts answer ok, saying its own error unless a test makes the failure another way. Made to fail as it is
/// stopped, an aim instead runs until it is cancelled, and fails then.
/// </summary>
internal sealed class FailingCamera(
    bool failsAsStopped = false, Func<Exception>? failure = null, Exception? captureFailure = null) : ICamera
{
    /// <summary>What each failed aim says.</summary>
    public const string Error = "the motor driver refused the move";

    private readonly TaskCompletionSource _turning = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _asked;

    /// <summary>It never moves, so it faces home.</summary>
    public AimAngles Aim => AimAngles.Home;

    /// <summary>The pretend camera's reach.</summary>
    public AimReach Reach { get; } = new(new AngleRange(-35, 35), new AngleRange(-35, 35));

    /// <summary>The pretend camera's limits.</summary>
    public PictureLimits Limits => PictureLimits.Provisional;

    /// <summary>No: it has no module to keep open.</summary>
    public bool MayKeepItsModuleOpen => false;

    /// <summary>How many aims it was asked for.</summary>
    public int Asked => Volatile.Read(ref _asked);

    /// <summary>Done once an aim has started.</summary>
    public Task Turning => _turning.Task;

    /// <summary>Its camera module and head answer ok, so only the software fails.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartHealth>>(
            [PartHealth.Ok(DevicePart.CameraModule), PartHealth.Ok(DevicePart.HeadPosition)]);

    /// <summary>Fails at once, or, made to fail as it is stopped, once it is cancelled.</summary>
    public async Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _asked);
        _turning.TrySetResult();

        // Runs until it is stopped, then fails as it stops instead of saying it was cancelled.
        if (failsAsStopped)
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken)
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        throw failure?.Invoke() ?? new InvalidOperationException(Error);
    }

    /// <summary>It takes no pictures, and fails each one the way the test chose, if it did.</summary>
    public Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken) =>
        Task.FromException<CameraFrame>(captureFailure ?? new NotSupportedException());

    /// <summary>It judges no scene: only its aims are under test.</summary>
    public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken) =>
        Task.FromException<SceneLight>(new NotSupportedException());
}
