namespace Nagwag.Devices.Service.Guards;

/// <summary>
/// Says whether the service has passed its start's check of where it listens. Requests and the camera's own work both
/// wait for it, and only the service opens it, once that check has passed.
/// </summary>
/// <remarks>
/// A one-way latch with a fail-safe default: it starts closed and can only open, so a start that fails, or never
/// reaches the check, lets nothing through and moves nothing. It knows nothing of HTTP or of the camera, so the gate
/// in front of the requests and the camera's controller read the same signal without depending on each other.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0007-a-tool-call-carries-a-short-lived-token.md">decision record 0007: a tool call carries a short-lived token</seealso>
internal sealed class StartupSignal
{
    // Whoever waits carries on on a thread of its own, never inside the call that opened the signal.
    private readonly TaskCompletionSource _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Whether the check has passed.</summary>
    public bool IsOpen => _opened.Task.IsCompleted;

    /// <summary>Opens it for good; opening it again changes nothing. Only the service opens it.</summary>
    internal void Open() => _opened.TrySetResult();

    /// <summary>Waits until the check has passed, or until the waiter gives up.</summary>
    public Task WaitUntilOpenAsync(CancellationToken cancellationToken) => _opened.Task.WaitAsync(cancellationToken);
}
