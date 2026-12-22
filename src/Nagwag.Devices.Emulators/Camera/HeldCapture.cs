using Nagwag.Devices.Drivers.Camera.Hardware;

namespace Nagwag.Devices.Emulators.Camera;

/// <summary>
/// One still of the pretend camera hardware held so it won't end, standing for a child that is still running: a test
/// waits until the still has reached the hold, then ends it with the still or with a failure. A hold that heeds its
/// call-off ends at once when called off, as a child killed and reaped does; one that doesn't waits for the test, as a
/// child stuck in the kernel would.
/// </summary>
public sealed class HeldCapture
{
    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<CameraCause?> _ended;
    private readonly bool _heedsCallOff;

    /// <summary>A hold that ends at its call-off, or only when the test ends it.</summary>
    internal HeldCapture(bool heedsCallOff)
    {
        _ended = new TaskCompletionSource<CameraCause?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _heedsCallOff = heedsCallOff;
    }

    /// <summary>Done once the still has reached the hold.</summary>
    public Task Reached => _reached.Task;

    /// <summary>Ends the held still with its picture, as a child that finished.</summary>
    public void Release() => _ended.TrySetResult(null);

    /// <summary>Ends the held still with this failure, as the camera's port would name it.</summary>
    public void Fail(CameraCause cause) => _ended.TrySetResult(cause);

    /// <summary>Waits at the hold until the test ends it, or until it is called off if it heeds that.</summary>
    internal async Task WaitAsync(CancellationToken cancellationToken)
    {
        _reached.TrySetResult();
        var ending = _heedsCallOff ? _ended.Task.WaitAsync(cancellationToken) : _ended.Task;
        if (await ending is { } cause)
            throw new CaptureFailedException(cause);
    }
}
