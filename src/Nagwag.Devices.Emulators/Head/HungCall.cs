namespace Nagwag.Devices.Emulators.Head;

/// <summary>One call that hangs: a test waits until it is in, then lets it go.</summary>
public sealed class HungCall
{
    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Done once the call is in.</summary>
    public Task Reached => _reached.Task;

    /// <summary>Whether the test has let it go, though it may not have come back yet.</summary>
    internal bool IsLetGo => _letGo.Task.IsCompleted;

    /// <summary>Lets the call go on.</summary>
    public void LetGo() => _letGo.TrySetResult();

    /// <summary>Waits until the test lets go.</summary>
    internal Task WaitAsync()
    {
        _reached.TrySetResult();
        return _letGo.Task;
    }

    /// <summary>Holds this very thread until the test lets go, as a call stuck in the kernel would.</summary>
    internal void Wait() => WaitAsync().Wait();
}
