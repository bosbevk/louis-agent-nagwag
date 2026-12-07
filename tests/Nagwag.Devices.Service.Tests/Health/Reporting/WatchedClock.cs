using Microsoft.Extensions.Time.Testing;

namespace Nagwag.Devices.Service.Tests.Health.Reporting;

/// <summary>
/// The test's clock, which also says when a timer is first made on it, so a test moves the clock only once the
/// timer it means to move is there.
/// </summary>
internal sealed class WatchedClock : FakeTimeProvider
{
    private readonly TaskCompletionSource _timerMade = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly SemaphoreSlim _timersMade = new(0);

    /// <summary>Whether a timer has been made on this clock yet.</summary>
    public bool HasATimer => _timerMade.Task.IsCompleted;

    /// <summary>Makes the timer as the fake clock does, and says that one is made.</summary>
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = base.CreateTimer(callback, state, dueTime, period);
        _timerMade.TrySetResult();
        _timersMade.Release();
        return timer;
    }

    /// <summary>
    /// Waits for one more timer than the test has waited for so far, such as each wait a retry makes, or gives up
    /// after a while.
    /// </summary>
    public Task<bool> NextTimerMadeAsync(TimeSpan patience) => _timersMade.WaitAsync(patience);

    /// <summary>Waits until a timer is made on this clock, or gives up after a while.</summary>
    public async Task<bool> TimerMadeAsync(TimeSpan patience)
    {
        try
        {
            await _timerMade.Task.WaitAsync(patience);
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }
}
