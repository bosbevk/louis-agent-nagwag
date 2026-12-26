using Microsoft.Extensions.Time.Testing;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;

/// <summary>
/// A clock that only the test moves, and that knows which waits were begun on it. So a test never moves it before the
/// code it tests has begun to wait, and its time of day can jump alone, as a board's does when it is set right.
/// </summary>
public sealed class WaitedClock : FakeTimeProvider
{
    /// <summary>How long, in real time, something that should happen may take on a slow machine.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly Lock _gate = new();
    private readonly List<TimeSpan> _begun = [];
    private TimeSpan _jumped;

    /// <summary>Moves the time of day by this much, with no time passing.</summary>
    public void Jump(TimeSpan by) => _jumped += by;

    /// <summary>The time of day, with every jump so far.</summary>
    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + _jumped;

    /// <summary>The steady time, which no jump touches. The fake would else read it from the time of day.</summary>
    public override long GetTimestamp() => base.GetUtcNow().UtcTicks;

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = base.CreateTimer(callback, state, dueTime, period);
        lock (_gate) _begun.Add(dueTime);

        return timer;
    }

    /// <summary>Waits until a wait this long has begun that no test took notice of before.</summary>
    public async Task UntilWaitedForAsync(TimeSpan wait)
    {
        long startedAt = TimeProvider.System.GetTimestamp();
        bool hasBegun = TryNotice(wait);
        while (!hasBegun && TimeProvider.System.GetElapsedTime(startedAt) < Patience)
        {
            await Task.Delay(1).ConfigureAwait(false);
            hasBegun = TryNotice(wait);
        }

        Assert.That(hasBegun, $"in time, a wait of {wait} begins");
    }

    /// <summary>Waits until a wait this long has begun, and lets all of it pass.</summary>
    public async Task LetPassAsync(TimeSpan wait)
    {
        await UntilWaitedForAsync(wait).ConfigureAwait(false);
        Advance(wait);
    }

    /// <summary>Whether a wait this long has begun that nobody took notice of yet. Each one is told of once.</summary>
    public bool TryNotice(TimeSpan wait)
    {
        lock (_gate) return _begun.Remove(wait);
    }
}
