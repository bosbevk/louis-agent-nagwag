namespace Nagwag.Packs.Watch.Photos.Streaming.Following;

/// <summary>Gives up on a word with the Eye that takes too long.</summary>
/// <param name="limits">How long one may take.</param>
/// <param name="clock">The steady time.</param>
internal sealed class TimedCalls(StreamLimits limits, TimeProvider clock)
{
    /// <summary>One word with the Eye, given up when it takes too long. After the stop nothing of it counts.</summary>
    public async Task<T> AskAsync<T>(Func<CancellationToken, Task<T>> ask, CancellationToken stop)
    {
        using var time = new CancellationTokenSource(limits.CallTime, clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(stop, time.Token);
        var answer = await ask(either.Token).ConfigureAwait(false);
        stop.ThrowIfCancellationRequested();
        return answer;
    }
}
