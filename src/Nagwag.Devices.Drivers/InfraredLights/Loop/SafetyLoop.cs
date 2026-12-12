namespace Nagwag.Devices.Drivers.InfraredLights.Loop;

/// <summary>
/// Runs the driver's pass over its hardware once every period, on the clock it is given, until it is let go. A pass
/// that throws ends it, and it says so, for the watchdog to see. Letting it go waits for a pass under way only so long.
/// </summary>
internal sealed class SafetyLoop(
    TimeProvider time,
    TimeSpan period,
    TimeSpan letGoWait,
    Func<CancellationToken, Task> pass) : IAsyncDisposable
{
    private readonly CancellationTokenSource _stop = new();
    private volatile Task? _running;
    private int _disposed;

    /// <summary>Whether the loop was started and has stopped running, for any reason.</summary>
    public bool HasEnded => _running is { IsCompleted: true };

    /// <summary>Whether the loop was started and still runs: not ended, and not let go.</summary>
    public bool IsRunning => _running is { IsCompleted: false } && Volatile.Read(ref _disposed) == 0;

    /// <summary>Starts the passes; the first runs one period from now.</summary>
    public void Start() => _running = RunAsync(_stop.Token);

    /// <summary>
    /// Stops the passes and waits for the one under way, if any, at most the wait it was given; a second call does
    /// nothing.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
            return;

        await _stop.CancelAsync();
        try
        {
            if (_running is { } running)
                await running.WaitAsync(letGoWait, time);
        }
        catch (TimeoutException)
        {
            // A pass stuck in a call that never answers is walked away from, its token cancelled, and left running.
            return;
        }
        catch (Exception)
        {
            // How the loop ended was the watchdog's to see while it ran; letting it go only waits for it.
        }

        _stop.Dispose();
    }

    /// <summary>One pass per tick of the period, until the token stops it or a pass throws.</summary>
    private async Task RunAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(period, time);
        while (await timer.WaitForNextTickAsync(token))
            await pass(token);
    }
}
