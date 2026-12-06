using Nagwag.Devices.Contract.Camera;

namespace Nagwag.Devices.Service.Tests.Tools;

/// <summary>
/// A camera that stays mid-turn until the test lets it go, so a test can ask for a second pan, or cancel the first,
/// while the camera is still turning. Cancelled, it stops at the angle the test chose as the one it reached.
/// </summary>
internal sealed class HeldCamera(int stopsAt) : ICameraPan
{
    private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _turning = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _cancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _asked;

    /// <inheritdoc />
    public int Degrees { get; private set; }

    /// <inheritdoc />
    public PanLimits Reach { get; } = new(-35, 35);

    /// <summary>How many pans reached the camera.</summary>
    public int Asked => Volatile.Read(ref _asked);

    /// <summary>Done once a pan has reached the camera and it has started turning.</summary>
    public Task Turning => _turning.Task;

    /// <summary>Done once a turn's token was cancelled and the camera stopped where it was.</summary>
    public Task Cancelled => _cancelled.Task;

    /// <summary>Lets the turn under way finish, and every turn after it finish at once.</summary>
    public void LetGo() => _letGo.TrySetResult();

    /// <inheritdoc />
    public async Task PanToAsync(int degrees, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _asked);
        _turning.TrySetResult();

        try
        {
            await _letGo.Task.WaitAsync(cancellationToken);
            Degrees = degrees;
        }
        // A cancelled turn stops part of the way, and the camera faces the angle it reached.
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Degrees = stopsAt;
            _cancelled.TrySetResult();
            throw;
        }
    }
}
