namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Resting;

/// <summary>
/// Where a call made inside it goes on after a wait: nowhere, until the test lets it. So a test can act in the moment
/// between the end of what a call waited for and that call's next move.
/// </summary>
internal sealed class HeldContext : SynchronizationContext
{
    private readonly Lock _gate = new();
    private readonly Queue<(SendOrPostCallback Next, object? State)> _held = [];
    private bool _isOpen;

    /// <summary>Whether a call's wait is over and it is kept from going on.</summary>
    public bool HoldsACall
    {
        get
        {
            lock (_gate)
                return _held.Count > 0;
        }
    }

    /// <summary>Begins this call inside the context, and leaves the caller's own as it was.</summary>
    public Task Begin(Func<Task> call)
    {
        var before = Current;
        SetSynchronizationContext(this);
        try
        {
            return call();
        }
        finally
        {
            SetSynchronizationContext(before);
        }
    }

    /// <summary>Lets the held calls go on, and every later one at once.</summary>
    public void LetGo()
    {
        lock (_gate)
        {
            _isOpen = true;
            while (_held.TryDequeue(out var held)) base.Post(held.Next, held.State);
        }
    }

    /// <inheritdoc />
    public override void Post(SendOrPostCallback d, object? state)
    {
        lock (_gate)
        {
            if (_isOpen) base.Post(d, state);
            else _held.Enqueue((d, state));
        }
    }
}
