using ModelContextProtocol.Protocol;

namespace Nagwag.Packs.Watch.Photos.Asking;

/// <summary>
/// The camera's turn while somebody has it. It is given back once: by the ask when there was one, and else when it is
/// let go.
/// </summary>
internal sealed class HeldTurn(SemaphoreSlim free, PhotoLimits limits, TimeProvider clock) : IDisposable
{
    private bool _isGone;

    /// <summary>
    /// Asks the camera, in a task of its own that keeps the turn until the Eye has answered or had its time to. A
    /// caller who leaves only stops waiting for that task: the camera is still at work, and the next ask would meet it.
    /// </summary>
    /// <exception cref="TimeoutException">The Eye didn't answer in its time.</exception>
    public Task<CallToolResult> AskAsync(Func<CancellationToken, Task<CallToolResult>> ask)
    {
        ObjectDisposedException.ThrowIf(_isGone, this);
        _isGone = true;
        return AskAndGiveBackAsync(ask);
    }

    /// <summary>Gives the turn back, unless an ask has it or it was given back already.</summary>
    public void Dispose()
    {
        if (_isGone) return;

        _isGone = true;
        free.Release();
    }

    /// <summary>The Eye's answer. However it ends, the turn is free afterwards, also when the ask never ends.</summary>
    private async Task<CallToolResult> AskAndGiveBackAsync(Func<CancellationToken, Task<CallToolResult>> ask)
    {
        using var time = new CancellationTokenSource(limits.UntilAnswered, clock);
        try
        {
            // On a thread of its own, so an ask that blocks it can't keep the turn either.
            return await Task.Run(() => ask(time.Token), time.Token).WaitAsync(time.Token);
        }
        catch (OperationCanceledException) when (time.IsCancellationRequested)
        {
            throw new TimeoutException();
        }
        finally
        {
            free.Release();
        }
    }
}
