namespace Nagwag.Devices.Emulators.Lights;

/// <summary>
/// One call of the pretend lights held so it won't answer, standing for hardware that hangs: a test waits until the
/// call has reached the hold, then lets it go. It ignores its caller's token, as stuck hardware would.
/// </summary>
public sealed class HeldCall
{
    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Done once the call has reached the hold.</summary>
    public Task Reached => _reached.Task;

    /// <summary>Lets the held call go on.</summary>
    public void Release() => _released.TrySetResult();

    /// <summary>Waits at the hold until a test lets go.</summary>
    internal Task WaitAsync()
    {
        _reached.TrySetResult();
        return _released.Task;
    }
}
