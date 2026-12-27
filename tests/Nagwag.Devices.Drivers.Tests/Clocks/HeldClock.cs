using Microsoft.Extensions.Time.Testing;

namespace Nagwag.Devices.Drivers.Tests.Clocks;

/// <summary>
/// A fake clock that a test can make keep whoever next asks it for the steady time, so everybody else's turn comes
/// while that one is still in the middle of it. It keeps one of them, once.
/// </summary>
internal sealed class HeldClock : FakeTimeProvider
{
    /// <summary>The longest it keeps anyone, far past any wait of a test.</summary>
    private static readonly TimeSpan LongestHold = TimeSpan.FromMinutes(1);

    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _keepsTheNext;
    private int _timesAsked;

    /// <summary>Done once somebody is being kept.</summary>
    public Task Reached => _reached.Task;

    /// <summary>How often it was asked for the steady time, the one it keeps included.</summary>
    public int TimesAsked => Volatile.Read(ref _timesAsked);

    /// <summary>Keeps whoever asks next, until the test lets go.</summary>
    public void KeepTheNext() => Volatile.Write(ref _keepsTheNext, 1);

    /// <summary>Gives the one it keeps the time after all.</summary>
    public void LetGo() => _letGo.TrySetResult();

    /// <summary>The steady time, late for the one who is kept.</summary>
    public override long GetTimestamp()
    {
        Interlocked.Increment(ref _timesAsked);
        if (Interlocked.Exchange(ref _keepsTheNext, 0) == 1)
        {
            _reached.TrySetResult();
            _letGo.Task.Wait(LongestHold);
        }

        return base.GetTimestamp();
    }
}
