using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Tests.Tools.Fakes;

/// <summary>
/// A camera whose every turn fails with a software error, never a part's fault, while its parts answer ok, saying its
/// own error unless a test makes the failure another way. Made to fail as it is stopped, a turn instead runs until it
/// is cancelled, and fails then.
/// </summary>
internal sealed class FailingCamera(bool failsAsStopped = false, Func<Exception>? failure = null) : ICamera
{
    /// <summary>What each failed turn says.</summary>
    public const string Error = "the motor driver lost its place";

    private readonly TaskCompletionSource _turning = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _asked;

    /// <summary>It never turns, so it faces straight ahead.</summary>
    public int Degrees => 0;

    /// <summary>The pretend camera's reach.</summary>
    public AngleRange Reach { get; } = new(-35, 35);

    /// <summary>How many turns it was asked for.</summary>
    public int Asked => Volatile.Read(ref _asked);

    /// <summary>Done once a turn has started.</summary>
    public Task Turning => _turning.Task;

    /// <summary>Its camera module and head answer ok, so only the software fails.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartHealth>>(
            [PartHealth.Ok(DevicePart.CameraModule), PartHealth.Ok(DevicePart.HeadPosition)]);

    /// <summary>Fails at once, or, made to fail as it is stopped, once it is cancelled.</summary>
    public async Task PanToAsync(int degrees, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _asked);
        _turning.TrySetResult();

        // Runs until it is stopped, then fails as it stops instead of saying it was cancelled.
        if (failsAsStopped)
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken)
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        throw failure?.Invoke() ?? new InvalidOperationException(Error);
    }

    /// <summary>It takes no pictures: only its turns are under test.</summary>
    public Task<CameraFrame> CaptureAsync(CancellationToken cancellationToken) =>
        Task.FromException<CameraFrame>(new NotSupportedException());
}
