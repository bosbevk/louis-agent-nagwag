namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;

/// <summary>
/// A one-shot timer the bench's clock made, such as a call's deadline, which also says when it has been let go.
/// </summary>
public sealed class WatchedTimer(ITimer timer, TimeSpan dueTime) : ITimer
{
    private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>How long after it was made the timer was first due.</summary>
    public TimeSpan DueTime { get; } = dueTime;

    /// <summary>Done once whoever made the timer has disposed of it.</summary>
    public Task LetGo => _letGo.Task;

    /// <summary>Changes the timer as the fake clock's own would.</summary>
    public bool Change(TimeSpan dueTime, TimeSpan period) => timer.Change(dueTime, period);

    /// <summary>Disposes of the timer, and says it is let go.</summary>
    public void Dispose()
    {
        timer.Dispose();
        _letGo.TrySetResult();
    }

    /// <summary>Disposes of the timer, and says it is let go.</summary>
    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
